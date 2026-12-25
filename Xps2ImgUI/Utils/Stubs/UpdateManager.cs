#if STUB_UPDATEMANAGER
using System;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Xps2Img.Shared.Utils.System;
using Xps2ImgUI.Utils.Interfaces;

namespace Xps2ImgUI.Utils.Stubs;

internal sealed class UpdateManager : IUpdateManager
{
    public bool HasUpdate => true;

    public string? WhatsNew => "New update is here!";

    public string DownloadPageUrl => Utils.UpdateManager.ReleasesUrl;

    public bool Failed => _exception is not null;

    public bool Silent { get; private set; }

    public Exception? Exception => _exception;

    public Exception? CheckException => null;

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
        Task.Run(() => CheckCompleted?.Invoke(this, EventArgs.Empty));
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
            Utils.UpdateManager.CheckAccessAndInstall(Path.Combine(AssemblyInfo.ApplicationFolder, string.Format(Utils.UpdateManager.SetupDownload, Utils.UpdateManager.Architecture, AssemblyInfo.FileVersion)));
        }
        catch (Exception ex)
        {
            _exception = ex;
        }

        InstallationLaunched?.Invoke(this, EventArgs.Empty);
    }

    private volatile Exception? _exception;

    private volatile CancellationTokenSource? _downloadCancellation;

    private readonly Lock _downloadLock = new();
}
#endif
