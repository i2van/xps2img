using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Win32;

using Xps2Img.Shared.Localization;
using Xps2Img.Shared.Utils.System;

using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.Interfaces;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Utils;

internal sealed partial class UpdateManager : IUpdateManager
{
    [GeneratedRegex(@"^xps2imgsetup-(?<architecture>[a-z0-9]+)-(?<version>\d+\.\d+\.\d+)(?:\.\d+)?\.exe$", RegexOptions.IgnoreCase)]
    private static partial Regex SetupRegex();

    [GeneratedRegex(@"^[ \t]*[-*+][ \t]+", RegexOptions.Multiline)]
    private static partial Regex WhatsNewBulletRegex();

    // Added by GitHub to the generated release notes.
    [GeneratedRegex(@"^[ \t]*\**Full Changelog\**[ \t]*:.*\n?", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex FullChangelogRegex();

    // Release notes in other languages. Group name is the language code.
    [GeneratedRegex(@"<details>\s*<summary>\s*(?<uk>Українська)\s*</summary>(?<notes>.*?)</details>\s*", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LocalizedNotesRegex();

    public const string ReleasesUrl     = "https://github.com/i2van/xps2img/releases";
    private const string ReleasesApiUrl = "https://api.github.com/repos/i2van/xps2img/releases?per_page=100";

    internal const string SetupDownload = "Xps2ImgSetup-{0}-{1}.exe";

    // Created by the setup when it's started with /update, see Setup\Xps2ImgSetup.iss.
    private const string SetupMutex = "Xps2ImgSetupUpdateStarted";

    private const int SetupCancelledExitCode = 2;
    private const int ErrorCancelled         = 1223;

    // Setup matching OS, e.g., x64 for x86 application on 64-bit Windows.
    internal static readonly string Architecture = RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();

    internal static readonly string DownloadFolder =
        $"xps2img-update-{Guid.NewGuid().ToString().Split('-')[0]}";

    // ReSharper disable once StringLiteralTypo
    private static readonly string SetupCommandLineArguments =
        $@"/dir=""{AssemblyInfo.ApplicationFolder}"" /update /silent /nocancel {GetPortableArguments("/portable", "/tasks=\"\"")} /lang={{0}}";

    private static string GetPortableArguments(params string[] arguments) =>
        string.Join(" ", arguments.Select(static s => SettingsManager.IsPortable ? s : string.Empty)).Trim();

    private readonly record struct Release(Version Version, DateTime Published, string Notes, string? DownloadUrl, string FileName, string? PageUrl);

    public bool HasUpdate => _hasUpdate;

    public string? WhatsNew => _newReleases is { } newReleases ? GetWhatsNew(newReleases) : null;

    public string DownloadPageUrl => _downloadPageUrl ?? ReleasesUrl;

    public bool Failed => _exception is not null;

    public bool Silent { get; private set; }

    public Exception? Exception => _exception;

    // Cancelled download might be completed after the next check, so check has its own exception.
    public Exception? CheckException => _checkException;

    public event EventHandler? CheckCompleted;
    public event EventHandler? InstallationLaunched;
    public event AsyncCompletedEventHandler? DownloadFileCompleted;
    public event ProgressChangedEventHandler? DownloadProgressChanged;

    public static IUpdateManager Create() =>
        new
#if STUB_UPDATEMANAGER
            #warning *** STUB USED ***: Stubs.UpdateManager
            Stubs.
#endif
            UpdateManager();

    internal UpdateManager(string releasesApiUrl = ReleasesApiUrl, bool canUseProxy = true)
    {
        _releasesApiUrl = releasesApiUrl;
        _canUseProxy = canUseProxy;
    }

    public void CheckAsync(string version, bool silent = false)
    {
        Silent = silent;
        Task.Run(() => CheckAsyncInternal(version));
    }

    public void DownloadAsync()
    {
        _exception = null;
        _downloadedFile = null;

        // Should be set before download is started, otherwise immediate cancellation is lost.
        _downloadCancellation = new CancellationTokenSource();

        var cancellationToken = _downloadCancellation.Token;
        var previousDownload = _download;
        var url = _downloadUrl;
        var fileName = _downloadFileName;

        _download = Task.Run(() => DownloadAsyncInternal(previousDownload, url, fileName, cancellationToken));
    }

    public void CancelDownload()
    {
        lock (_downloadLock)
        {
            _downloadCancellation?.Cancel();
        }
    }

    internal Task DownloadTask => _download;

    public void InstallAsync() =>
        Task.Run(Install);

    private async Task CheckAsyncInternal(string version)
    {
        _useProxy = _canUseProxy;
        await CheckInternalAsync(version);

        if (CheckException is not null)
        {
            await Task.Delay(1000);

            _useProxy = false;
            await CheckInternalAsync(version);
        }

        if (CheckException is not null)
        {
            _useProxy = false;
        }

        CheckCompleted?.Invoke(this, EventArgs.Empty);
    }

    private async Task CheckInternalAsync(string version)
    {
        _hasUpdate = false;
        _downloadUrl = null;
        _downloadPageUrl = null;
        _checkException = null;
        _newReleases = null;

        try
        {
            using var httpClient = CreateHttpClient();
            using var releasesJson = JsonDocument.Parse(await httpClient.GetStringAsync(_releasesApiUrl));

            var currentVersion = Version.Parse(version);

            Release[] newReleases = [.. GetReleases(releasesJson.RootElement)
                                        .Where(r => r.Version > currentVersion)
                                        .OrderByDescending(static r => r.Version)];

            if (newReleases.Length == 0)
            {
                return;
            }

            var latestRelease = newReleases[0];

            _downloadFileName = latestRelease.FileName;
            _downloadUrl = latestRelease.DownloadUrl;
            _downloadPageUrl = latestRelease.PageUrl;
            _newReleases = newReleases;
            _hasUpdate = true;
        }
        catch (Exception ex)
        {
            _checkException = ex;
        }
    }

    private static IEnumerable<Release> GetReleases(JsonElement releases)
    {
        foreach (var release in releases.EnumerateArray())
        {
            if (release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean())
            {
                continue;
            }

            foreach (var asset in release.GetProperty("assets").EnumerateArray())
            {
                var fileName = asset.GetProperty("name").GetString() ?? string.Empty;

                if (!TryGetSetupVersion(fileName, out var version))
                {
                    continue;
                }

                yield return new Release(
                    version,
                    release.TryGetProperty("published_at", out var published) && published.ValueKind == JsonValueKind.String ? published.GetDateTime() : default,
                    release.TryGetProperty("body", out var body) && body.ValueKind == JsonValueKind.String ? body.GetString()! : string.Empty,
                    asset.GetProperty("browser_download_url").GetString(),
                    fileName,
                    release.TryGetProperty("html_url", out var pageUrl) ? pageUrl.GetString() : null);

                break;
            }
        }
    }

    internal static bool TryGetSetupVersion(string fileName, [NotNullWhen(true)] out Version? version)
    {
        version = null;

        var setupMatch = SetupRegex().Match(fileName);

        return setupMatch.Success &&
               string.Equals(setupMatch.Groups["architecture"].Value, Architecture, StringComparison.OrdinalIgnoreCase) &&
               Version.TryParse(setupMatch.Groups["version"].Value, out version);
    }

    private static string GetWhatsNew(IEnumerable<Release> releases) =>
        string.Join(Environment.NewLine + Environment.NewLine, releases.Select(static release =>
            string.Format(LocalizationManager.CurrentUICulture, Resources.Strings.WhatsNewDateFormat, release.Version, release.Published) +
            Environment.NewLine + Environment.NewLine +
            WhatsNewBulletRegex().Replace(FullChangelogRegex().Replace(GetLocalizedNotes(release.Notes), string.Empty).ReplaceLineEndings().Trim(), Resources.Strings.WhatsNewBullet)));

    private static string GetLocalizedNotes(string notes)
    {
        var language = LocalizationManager.CurrentUICulture.TwoLetterISOLanguageName;

        return LocalizedNotesRegex().Matches(notes).FirstOrDefault(m => m.Groups[language].Success)?.Groups["notes"].Value
            ?? LocalizedNotesRegex().Replace(notes, string.Empty);
    }

    private HttpClient CreateHttpClient()
    {
        var httpClient = new HttpClient(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            UseProxy = _useProxy,
            DefaultProxyCredentials = CredentialCache.DefaultCredentials
        });

        httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(Program.ProductName, AssemblyInfo.FileVersion));
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        return httpClient;
    }

    private async Task DownloadAsyncInternal(Task previousDownload, string? url, string? fileName, CancellationToken cancellationToken)
    {
        // Cancelled download might be still using the same file.
        await previousDownload.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        string? downloadedFile = null;
        Exception? error = null;

        try
        {
            if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(fileName))
            {
                throw new InvalidOperationException(Resources.Strings.UpdateDownloadUrlIsNotSet);
            }

            var downloadFolder = Path.Combine(Path.GetTempPath(), DownloadFolder);
            Directory.CreateDirectory(downloadFolder);

            downloadedFile = Path.Combine(downloadFolder, Path.GetFileName(fileName));

            await DownloadFileAsync(url, downloadedFile, cancellationToken);
        }
        catch (Exception ex)
        {
            error = ex;
        }

        if (error is not null)
        {
            DeleteDownloadedFile();
        }

        // Nobody waits for the cancelled download, but the next one might be active already.
        // Lock guarantees that nothing is reported once CancelDownload has returned.
        lock (_downloadLock)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                _exception = error;
                _downloadedFile = error is null ? downloadedFile : null;

                DownloadFileCompleted?.Invoke(this, new AsyncCompletedEventArgs(error, false, null));

                return;
            }
        }

        DeleteDownloadedFile();

        void DeleteDownloadedFile()
        {
            if (downloadedFile is null)
            {
                return;
            }

            try
            {
                File.Delete(downloadedFile);
            }
            catch
            {
                // Ignored.
            }
        }
    }

    private async Task DownloadFileAsync(string url, string fileName, CancellationToken cancellationToken)
    {
        using var httpClient = CreateHttpClient();
        using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength ?? 0;

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var target = File.Create(fileName);

        var buffer = new byte[81920];
        var receivedBytes = 0L;
        var lastProgressPercentage = -1;

        int bytesRead;
        while ((bytesRead = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);

            receivedBytes += bytesRead;

            if (totalBytes <= 0)
            {
                continue;
            }

            var progressPercentage = (int)(receivedBytes * 100 / totalBytes);
            if (progressPercentage == lastProgressPercentage)
            {
                continue;
            }

            lastProgressPercentage = progressPercentage;

            lock (_downloadLock)
            {
                cancellationToken.ThrowIfCancellationRequested();
                DownloadProgressChanged?.Invoke(this, new ProgressChangedEventArgs(progressPercentage, null));
            }
        }
    }

    private void Install()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_downloadedFile))
            {
                throw new InvalidOperationException(Resources.Strings.UpdateFileIsNotFound);
            }

            CheckAccessAndInstall(_downloadedFile);
        }
        catch (Exception ex)
        {
            _exception = ex;
        }

        InstallationLaunched?.Invoke(this, EventArgs.Empty);
    }

    internal static void CheckAccessAndInstall(string setup)
    {
        // Setup languages are named en and uk, i.e., without the region.
        var arguments = string.Format(SetupCommandLineArguments, LocalizationManager.CurrentUICulture.TwoLetterISOLanguageName);

        // Setup installs for the current user only by default and elevates itself for all users, so the application is launched as the original user.
        if (!SettingsManager.IsPortable && IsInstalledForAllUsers(AssemblyInfo.ApplicationFolder) || !IsDirectoryWritableForCurrentUser(AssemblyInfo.ApplicationFolder))
        {
            // ReSharper disable once StringLiteralTypo
            arguments += " /allusers";
        }

        using var process = Process.Start(new ProcessStartInfo(setup, arguments) { UseShellExecute = false })!;

        WaitForSetup(process, SetupMutex);
    }

    // Elevation is requested by the setup process, so it has to be waited for.
    internal static void WaitForSetup(Process process, string setupMutex)
    {
        while (!process.WaitForExit(100))
        {
            if (MutexExists(setupMutex))
            {
                return;
            }
        }

        switch (process.ExitCode)
        {
            case 0:
                return;
            case SetupCancelledExitCode:
                throw new Win32Exception(ErrorCancelled);
            default:
                throw new InvalidOperationException($"{Path.GetFileName(process.StartInfo.FileName)}: {process.ExitCode}");
        }
    }

    private static bool MutexExists(string name)
    {
        try
        {
            if (!Mutex.TryOpenExisting(name, out var mutex))
            {
                return false;
            }

            mutex.Dispose();
        }
        catch (UnauthorizedAccessException)
        {
            // Created by the elevated setup.
        }

        return true;
    }

    private static bool IsInstalledForAllUsers(string folder)
    {
        // Setup architecture might differ from the application one.
        foreach (var registryView in (RegistryView[])[RegistryView.Registry64, RegistryView.Registry32])
        {
            using var localMachine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, registryView);
            if (IsInstalled(localMachine, folder))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsInstalled(RegistryKey root, string folder)
    {
        using var key = root.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\Uninstall\{SettingsManager.DataFolderName}_is1");

        return key?.GetValue("Inno Setup: App Path") is string path &&
               string.Equals(Path.TrimEndingDirectorySeparator(path), Path.TrimEndingDirectorySeparator(folder), StringComparison.OrdinalIgnoreCase);
    }

    // Effective access depends on the process token, so it's checked by creating a file.
    internal static bool IsDirectoryWritableForCurrentUser(string path)
    {
        try
        {
            using var _ = new FileStream(Path.Combine(path, Path.GetRandomFileName()), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);

            return true;
        }
        catch
        {
            return false;
        }
    }

    private volatile bool _useProxy;
    private volatile bool _hasUpdate;

    private volatile Exception? _exception;
    private volatile Exception? _checkException;

    private volatile string? _downloadUrl;
    private volatile string? _downloadPageUrl;
    private volatile string? _downloadFileName;
    private volatile string? _downloadedFile;

    private volatile Release[]? _newReleases;

    private volatile CancellationTokenSource? _downloadCancellation;

    private Task _download = Task.CompletedTask;

    private readonly Lock _downloadLock = new();

    private readonly string _releasesApiUrl;
    private readonly bool _canUseProxy;
}
