using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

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

        updateManager.CheckAsync("1.0.0.0");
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

        updateManager.CheckAsync("1.0.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        await Assert.That(updateManager.CheckException).IsNull();
        await Assert.That(updateManager.DownloadPageUrl).IsEqualTo(server.GetReleasePageUrl("99.0.0.0"));
    }

    [Test]
    public async Task WhatsNew_KeepsEmptyLinesAndSkipsFullChangelog()
    {
        using var server = new UpdateServer("Intro\n\n- First\n- Second\n\n  * Third\n\nOutro\n\n\n**Full Changelog**: https://github.com/i2van/xps2img/compare/98.0.0.0...99.0.0.0");

        var updateManager = new UpdateManager(server.ReleasesUrl, canUseProxy: false);

        var checkCompleted = NewCompletionSource<bool>();
        updateManager.CheckCompleted += delegate { checkCompleted.TrySetResult(true); };

        updateManager.CheckAsync("98.0.0.0");
        await checkCompleted.Task.WaitAsync(Timeout);

        var bullet = Xps2ImgUI.Resources.Strings.WhatsNewBullet;

        await Assert.That(updateManager.CheckException).IsNull();
        await Assert.That(updateManager.WhatsNew!.ReplaceLineEndings("\n")).EndsWith($")\n\nIntro\n\n{bullet}First\n{bullet}Second\n\n{bullet}Third\n\nOutro");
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
        public static readonly string FileName = GetFileName("99.0.0.0");
        public static readonly byte[] Content = [.. Encoding.ASCII.GetBytes(new string('x', 200_000))];

        private readonly HttpListener _listener = new();
        private readonly CancellationTokenSource _stopped = new();
        private readonly string _url;
        private readonly string _notes;

        private volatile bool _isStalled;

        public bool IsStalled
        {
            set => _isStalled = value;
        }

        public string ReleasesUrl => _url + "releases";

        public string GetReleasePageUrl(string version) => $"{ReleasesUrl}/tag/{version}";

        public UpdateServer(string notes = "")
        {
            _notes = notes;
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
                                      NewRelease("98.0.0.0"),
                                      NewRelease("99.0.0.0")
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
