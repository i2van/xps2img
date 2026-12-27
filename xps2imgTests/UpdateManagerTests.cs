using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Win32;

using Xps2ImgUI.Utils;

namespace Xps2ImgTests;

public sealed class UpdateManagerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    // Download folder is shared.
    [Test]
    [NotInParallel]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DownloadAsync_IsNotAffectedByCancelledDownload(bool waitForProgress)
    {
        using var server = new UpdateServer();

        var updateManager = new UpdateManager(server.ReleasesUrl, canUseProxy: false);

        var checkCompleted = NewCompletionSource<bool>();
        updateManager.CheckCompleted += delegate { checkCompleted.TrySetResult(true); };

        var progressChanged = NewCompletionSource<bool>();
        updateManager.DownloadProgressChanged += delegate { progressChanged.TrySetResult(true); };

        var completed = new ConcurrentQueue<AsyncCompletedEventArgs>();
        var downloadCompleted = NewCompletionSource<bool>();
        updateManager.DownloadFileCompleted += (_, e) =>
        {
            completed.Enqueue(e);
            downloadCompleted.TrySetResult(true);
        };

        updateManager.CheckAsync("1.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        await Assert.That(updateManager.CheckException).IsNull();
        await Assert.That(updateManager.HasUpdate).IsTrue();

        var downloadFolder = Path.Combine(Path.GetTempPath(), UpdateManager.DownloadFolder);

        try
        {
            server.IsStalled = true;
            updateManager.DownloadAsync();

            if (waitForProgress)
            {
                await progressChanged.Task.WaitAsync(Timeout);
            }

            updateManager.CancelDownload();

            server.IsStalled = false;
            updateManager.DownloadAsync();

            await downloadCompleted.Task.WaitAsync(Timeout);

            await Assert.That(completed.Count).IsEqualTo(1);
            await Assert.That(completed.TryPeek(out var result) && result is { Error: null, Cancelled: false }).IsTrue();
            await Assert.That(updateManager.Failed).IsFalse();
            await Assert.That(File.ReadAllBytes(Path.Combine(downloadFolder, UpdateServer.FileName)).AsSpan().SequenceEqual(UpdateServer.Content)).IsTrue();
        }
        finally
        {
            // Should not throw, otherwise the original test failure would be hidden.
            updateManager.CancelDownload();
            await updateManager.DownloadTask.WaitAsync(Timeout).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            await DeleteFolderAsync(downloadFolder);
        }
    }

    [Test]
    public async Task DownloadPageUrl_IsLatestReleasePage()
    {
        using var server = new UpdateServer();

        var updateManager = new UpdateManager(server.ReleasesUrl, canUseProxy: false);

        var checkCompleted = NewCompletionSource<bool>();
        updateManager.CheckCompleted += delegate { checkCompleted.TrySetResult(true); };

        await Assert.That(updateManager.DownloadPageUrl).IsEqualTo(UpdateManager.ReleasesUrl);

        updateManager.CheckAsync("1.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        await Assert.That(updateManager.CheckException).IsNull();
        await Assert.That(updateManager.DownloadPageUrl).IsEqualTo(server.GetReleasePageUrl("99.0.0"));
    }

    [Test]
    [Arguments("99.0.0", false)]
    [Arguments("99.0.0.0", false)]
    [Arguments("99.0.1", true)]
    [Arguments("99.0.1.0", true)]
    public async Task HasUpdate_ComparesThreeVersionParts(string releaseVersion, bool hasUpdate)
    {
        using var server = new UpdateServer(latestVersion: releaseVersion);

        var updateManager = new UpdateManager(server.ReleasesUrl, canUseProxy: false);

        var checkCompleted = NewCompletionSource<bool>();
        updateManager.CheckCompleted += delegate { checkCompleted.TrySetResult(true); };

        updateManager.CheckAsync("99.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        await Assert.That(updateManager.CheckException).IsNull();
        await Assert.That(updateManager.HasUpdate).IsEqualTo(hasUpdate);
    }

    [Test]
    public async Task HasUpdate_SkipsSetupWithInvalidVersion()
    {
        using var server = new UpdateServer(latestVersion: "99.0.99999999999");

        var updateManager = new UpdateManager(server.ReleasesUrl, canUseProxy: false);

        var checkCompleted = NewCompletionSource<bool>();
        updateManager.CheckCompleted += delegate { checkCompleted.TrySetResult(true); };

        updateManager.CheckAsync("1.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        await Assert.That(updateManager.CheckException).IsNull();
        await Assert.That(updateManager.HasUpdate).IsTrue();
        await Assert.That(updateManager.DownloadPageUrl).IsEqualTo(server.GetReleasePageUrl("98.0.0"));
    }

    [Test]
    public async Task WhatsNew_KeepsEmptyLinesAndSkipsFullChangelog()
    {
        using var server = new UpdateServer("Intro\n\n- First\n- Second\n\n  * Third\n\nOutro\n\n\n**Full Changelog**: https://github.com/i2van/xps2img/compare/98.0.0...99.0.0");

        var updateManager = new UpdateManager(server.ReleasesUrl, canUseProxy: false);

        var checkCompleted = NewCompletionSource<bool>();
        updateManager.CheckCompleted += delegate { checkCompleted.TrySetResult(true); };

        updateManager.CheckAsync("98.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        var bullet = Xps2ImgUI.Resources.Strings.WhatsNewBullet;

        await Assert.That(updateManager.CheckException).IsNull();
        await Assert.That(updateManager.WhatsNew!.ReplaceLineEndings("\n")).EndsWith($")\n\nIntro\n\n{bullet}First\n{bullet}Second\n\n{bullet}Third\n\nOutro");
    }

    [Test]
    [Arguments("English\n\n- First\n\n<details>\n<summary>Українська</summary>\n\nУкраїнською\n\n- Перше\n\n</details>\n\n**Full Changelog**: https://github.com", "English\n\n{0}First", "Українською\n\n{0}Перше")]
    [Arguments("Before\n\n<details><summary>Українська</summary>Українською</details>\n\nAfter", "Before\n\nAfter", "Українською")]
    [Arguments("English\n\n- First", "English\n\n{0}First", "English\n\n{0}First")]
    [Arguments("<details><summary>More</summary>Details</details>", "<details><summary>More</summary>Details</details>", "<details><summary>More</summary>Details</details>")]
    public async Task WhatsNew_IsInApplicationLanguage(string notes, string expectedEnglish, string expectedUkrainian)
    {
        using var server = new UpdateServer(notes);

        var updateManager = new UpdateManager(server.ReleasesUrl, canUseProxy: false);

        var checkCompleted = NewCompletionSource<bool>();
        updateManager.CheckCompleted += delegate { checkCompleted.TrySetResult(true); };

        updateManager.CheckAsync("98.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        // Language might be changed after the check.
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        await Assert.That(GetNotes()).IsEqualTo(Format(expectedEnglish));

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk-UA");
        await Assert.That(GetNotes()).IsEqualTo(Format(expectedUkrainian));

        string GetNotes() => updateManager.WhatsNew!.ReplaceLineEndings("\n").Split(")\n\n", 2)[1];

        static string Format(string expected) => string.Format(expected, Xps2ImgUI.Resources.Strings.WhatsNewBullet);
    }

    [Test]
    public async Task IsDirectoryWritableForCurrentUser_IgnoresAccessOfOtherAccounts()
    {
        var folder = Directory.CreateTempSubdirectory("xps2img-");

        try
        {
            await Assert.That(UpdateManager.IsDirectoryWritableForCurrentUser(folder.FullName)).IsTrue();
            await Assert.That(folder.EnumerateFileSystemInfos()).IsEmpty();

            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ReadAndExecute | FileSystemRights.Delete, AccessControlType.Allow));
            folder.SetAccessControl(security);

            await Assert.That(UpdateManager.IsDirectoryWritableForCurrentUser(folder.FullName)).IsFalse();
        }
        finally
        {
            await DeleteFolderAsync(folder.FullName);
        }
    }

    [Test]
    public async Task WaitForSetup_ReturnsWhenSetupIsStarted()
    {
        var mutexName = $"xps2img-tests-{Guid.NewGuid():N}";

        using var setup = StartCommand("pause");

        try
        {
            var wait = Task.Run(() => UpdateManager.WaitForSetup(setup, mutexName));

            await Task.Delay(500);
            await Assert.That(wait.IsCompleted).IsFalse();

            using var mutex = new Mutex(false, mutexName);

            await wait.WaitAsync(Timeout);
            await Assert.That(setup.HasExited).IsFalse();
        }
        finally
        {
            setup.Kill();
        }
    }

    [Test]
    public async Task WaitForSetup_FailsWhenSetupIsNotStarted()
    {
        var mutexName = $"xps2img-tests-{Guid.NewGuid():N}";

        using var cancelled = StartCommand("exit 2");
        var exception = await Assert.That(() => UpdateManager.WaitForSetup(cancelled, mutexName)).Throws<Win32Exception>();
        await Assert.That(exception!.NativeErrorCode).IsEqualTo(1223);

        using var failed = StartCommand("exit 1");
        await Assert.That(() => UpdateManager.WaitForSetup(failed, mutexName)).Throws<InvalidOperationException>();
    }

    private static Process StartCommand(string command) =>
        Process.Start(new ProcessStartInfo("cmd.exe", $"/c {command}") { CreateNoWindow = true, RedirectStandardInput = true })!;

    [Test]
    [Arguments(@"C:\Apps\Converter", true)]
    [Arguments(@"c:\apps\converter\", true)]
    [Arguments(@"C:\Apps\Converter 2", false)]
    public async Task IsInstalled_ChecksInstallationFolder(string folder, bool expected)
    {
        var testKey = $@"Software\xps2img-tests-{Guid.NewGuid():N}";

        using var root = Registry.CurrentUser.CreateSubKey(testKey);

        try
        {
            await Assert.That(UpdateManager.IsInstalled(root, folder)).IsFalse();

            // Must match AppName of the setup.
            using (var key = root.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\XPS to Images Converter_is1"))
            {
                key.SetValue("Inno Setup: App Path", @"C:\Apps\Converter");
            }

            await Assert.That(UpdateManager.IsInstalled(root, folder)).IsEqualTo(expected);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(testKey);
        }
    }

    private static async Task DeleteFolderAsync(string folder)
    {
        for (var attempt = 0; attempt < 50 && Directory.Exists(folder); attempt++)
        {
            try
            {
                Directory.Delete(folder, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // File might be still in use, by antivirus for example.
                await Task.Delay(100);
            }
        }
    }

    private static TaskCompletionSource<T> NewCompletionSource<T>() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class UpdateServer : IDisposable
    {
        private const string LatestVersion = "99.0.0";

        public static readonly string FileName = GetFileName(LatestVersion);
        public static readonly byte[] Content = [.. Encoding.ASCII.GetBytes(new string('x', 200_000))];

        private readonly HttpListener _listener = new();
        private readonly CancellationTokenSource _stopped = new();
        private readonly string _url;
        private readonly string _notes;
        private readonly string _latestVersion;

        private volatile bool _isStalled;

        public bool IsStalled
        {
            set => _isStalled = value;
        }

        public string ReleasesUrl => _url + "releases";

        public string GetReleasePageUrl(string version) => $"{ReleasesUrl}/tag/{version}";

        public UpdateServer(string notes = "", string latestVersion = LatestVersion)
        {
            _notes = notes;
            _latestVersion = latestVersion;
            _url = $"http://localhost:{GetFreePort()}/";
            _listener.Prefixes.Add(_url);
            _listener.Start();
            _ = Task.Run(ListenAsync);
        }

        public void Dispose()
        {
            _stopped.Cancel();
            _listener.Close();
        }

        private static string GetFileName(string version) =>
            string.Format(UpdateManager.SetupDownload, UpdateManager.Architecture, version);

        private object NewRelease(string version) =>
            new { draft = false, prerelease = false, html_url = GetReleasePageUrl(version), body = _notes, assets = new[] { new { name = GetFileName(version), browser_download_url = _url + GetFileName(version) } } };

        private static int GetFreePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        private async Task ListenAsync()
        {
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                _ = RespondAsync(context, _isStalled);
            }
        }

        private async Task RespondAsync(HttpListenerContext context, bool isStalled)
        {
            try
            {
                using var response = context.Response;

                var content = context.Request.Url!.AbsolutePath == "/releases"
                                ? JsonSerializer.SerializeToUtf8Bytes(new[]
                                  {
                                      NewRelease("98.0.0"),
                                      NewRelease(_latestVersion)
                                  })
                                : Content;

                response.ContentLength64 = content.Length;

                var sent = isStalled ? content.Length / 2 : content.Length;
                await response.OutputStream.WriteAsync(content.AsMemory(0, sent));
                await response.OutputStream.FlushAsync();

                if (isStalled)
                {
                    await Task.Delay(System.Threading.Timeout.Infinite, _stopped.Token);
                }
            }
            catch (Exception ex) when (ex is HttpListenerException or OperationCanceledException or ObjectDisposedException or InvalidOperationException)
            {
                // Client or server has been disconnected.
            }
        }
    }
}
