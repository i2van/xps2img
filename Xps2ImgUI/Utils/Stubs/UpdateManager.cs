#if STUB_UPDATEMANAGER
using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

using Xps2Img.Shared.Utils.System;

using Xps2ImgUI.Utils.Interfaces;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Utils.Stubs;

// Updates from the setup files located next to the application.
internal sealed class UpdateManager : IUpdateManager
{
    private readonly record struct Setup(Version Version, string FileName);

    public bool HasUpdate => _setups.Length > 0;

    public string? WhatsNew => HasUpdate
        ? $"""
          Version {_setups[0].Version}

          Updater stub: setup files are taken from the application folder.
          Application version: {AssemblyInfo.FileVersion}
          Setup files found: {_setups.Length}
          """
        : null;

    public string DownloadPageUrl => Utils.UpdateManager.ReleasesUrl;

    public bool Failed => _exception is not null;

    public bool Silent { get; private set; }

    public Exception? Exception => _exception;

    public Exception? CheckException => _checkException;

    public event EventHandler? CheckCompleted;
    public event EventHandler? InstallationLaunched;
    public event AsyncCompletedEventHandler? DownloadFileCompleted;
    public event ProgressChangedEventHandler? DownloadProgressChanged;

    internal UpdateManager()
    {
    }

    public void CheckAsync(string version, bool silent = false)
    {
        Silent = silent;
        Task.Run(() => Check(version));
    }

    // Shown once update is confirmed.
    public bool SelectSetup(IntPtr ownerWindowHandle)
    {
        return TaskDialogUtils.Show(
            ownerWindowHandle,
            Resources.Strings.WindowTitle,
            "Available Versions",
            $"Application version is {AssemblyInfo.FileVersion}. Which version would you like to update to?",
            TaskDialogIcon.Information,
            AddButtons) == DialogResult.OK;

        void AddButtons(TaskDialogPage page)
        {
            foreach (var setup in _setups)
            {
                var button = new TaskDialogCommandLinkButton($"Update to {setup.Version}", setup.FileName) { Tag = DialogResult.OK };
                button.Click += delegate { _setupFile = Path.Combine(AssemblyInfo.ApplicationFolder, setup.FileName); };
                page.Buttons.Add(button);
            }

            page.Buttons.Add(new TaskDialogCommandLinkButton("&No, Back to Application") { Tag = DialogResult.Cancel });
        }
    }

    public void DownloadAsync()
    {
        _exception = null;
        _downloadCancellation = new CancellationTokenSource();

        var cancellationToken = _downloadCancellation.Token;

        Task.Run(() => DownloadAsyncInternal(cancellationToken));
    }

    public void CancelDownload()
    {
        lock (_downloadLock)
        {
            _downloadCancellation?.Cancel();
        }
    }

    public void InstallAsync() =>
        Task.Run(Install);

    private void Check(string version)
    {
        _checkException = null;
        _setups = [];

        try
        {
            var currentVersion = Version.Parse(version);

            _setups = [.. Directory.EnumerateFiles(AssemblyInfo.ApplicationFolder, "*.exe")
                            .Select(static file => Path.GetFileName(file))
                            .Select(static fileName => Utils.UpdateManager.TryGetSetupVersion(fileName, out var setupVersion) ? new Setup(setupVersion, fileName) : default)
                            .Where(setup => setup.Version is not null && setup.Version != currentVersion)
                            .OrderByDescending(static setup => setup.Version)];
        }
        catch (Exception ex)
        {
            _checkException = ex;
        }

        CheckCompleted?.Invoke(this, EventArgs.Empty);
    }

    private async Task DownloadAsyncInternal(CancellationToken cancellationToken)
    {
        for (var progressPercentage = 0; progressPercentage <= 100; progressPercentage += 5)
        {
            // Lock guarantees that nothing is reported once CancelDownload has returned.
            lock (_downloadLock)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                DownloadProgressChanged?.Invoke(this, new ProgressChangedEventArgs(progressPercentage, null));
            }

            await Task.Delay(100);
        }

        lock (_downloadLock)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                DownloadFileCompleted?.Invoke(this, new AsyncCompletedEventArgs(null, false, null));
            }
        }
    }

    private void Install()
    {
        try
        {
            Utils.UpdateManager.CheckAccessAndInstall(_setupFile!);
        }
        catch (Exception ex)
        {
            _exception = ex;
        }

        InstallationLaunched?.Invoke(this, EventArgs.Empty);
    }

    private volatile Setup[] _setups = [];
    private volatile string? _setupFile;

    private volatile Exception? _exception;
    private volatile Exception? _checkException;

    private volatile CancellationTokenSource? _downloadCancellation;

    private readonly Lock _downloadLock = new();
}
#endif
