using System;
using System.Windows.Forms;

using Xps2Img.Shared.Setup;
using Xps2Img.Shared.Utils.System;
using Xps2Img.Shared.Utils.UI;

using Xps2ImgLib.Utils.Disposables;

using Xps2ImgUI.Utils;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI;

public partial class MainForm
{
    private bool CheckForUpdatesEnabled
    {
        get => _updatesToolStripButtonItem.ToolStripItem!.Enabled;
        set => _updatesToolStripButtonItem.ToolStripItem!.Enabled = value;
    }

    private void CheckForUpdates(bool periodicUpdatesCheck = false)
    {
        if (Model.IsBatchMode || periodicUpdatesCheck && !_preferences.ShouldCheckForUpdates)
        {
            return;
        }

        CheckForUpdatesEnabled = false;

        _updateManager.CheckAsync(AssemblyInfo.FileVersion!, periodicUpdatesCheck);
    }

    private void UpdateCheckCompleted(object? sender, EventArgs e)
    {
        if (WaitIdle(UpdateCheckCompleted))
        {
            return;
        }

        var checkException = _updateManager.CheckException;

        // Failed check is repeated on the next launch.
        if (checkException is null)
        {
            _preferences.LastCheckedForUpdates = DateTime.UtcNow;
        }

        // Stays disabled till the application exits or setup launch fails.
        var isInstalling = false;

        using (new DisposableAction(() => CheckForUpdatesEnabled = !isInstalling))
        {
            if (Model.IsBatchMode || Model.ShutdownRequested)
            {
                return;
            }

            if (checkException is not null)
            {
                if (!_updateManager.Silent && ShowConfirmationMessageBox(Resources.Strings.UpdatesCheckFailedWarning, exception: checkException))
                {
                    Explorer.ShellExecute(UpdateManager.ReleasesUrl);
                }
                return;
            }

            if (_updateManager.HasUpdate)
            {
                if (ConfirmUpdate())
                {
                    isInstalling = BeginUpdateInstallation();
                    if (isInstalling)
                    {
                        return;
                    }

                    if (OpenSiteOnError(Resources.Strings.DownloadFailedWarning))
                    {
                        return;
                    }
                }
                return;
            }

            if (!_updateManager.Silent)
            {
                ShowMessageBox(Resources.Strings.UpdateNoNewVersionAvailable, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }

    private bool ConfirmUpdate()
    {
        var confirmed = ShowConfirmationMessageBox(Resources.Strings.NewUpdateIsAvailable, $"{Environment.NewLine}{Environment.NewLine}{_updateManager.WhatsNew}{Environment.NewLine}", MessageBoxDefaultButton.Button1, MessageBoxIcon.Information);

#if STUB_UPDATEMANAGER
        confirmed = confirmed && ((Utils.Stubs.UpdateManager)_updateManager).SelectSetup(Handle);
#endif

        return confirmed;
    }

    private bool BeginUpdateInstallation()
    {
        using (new ModalGuard())
        {
            using (var updateDownloadForm = new UpdateDownloadForm(_updateManager))
            {
                var dialogResult = updateDownloadForm.ShowDialog();
                if (dialogResult == DialogResult.OK)
                {
                    SetupGuard.Leave();
                    _updateManager.InstallAsync();
                    return true;
                }
            }
        }
        return false;
    }

    private void UpdateInstallationLaunched(object? sender, EventArgs eventArgs)
    {
        if (WaitIdle(UpdateInstallationLaunched))
        {
            return;
        }

        if (OpenSiteOnError(Resources.Strings.UpdateFailedWarning, UpdateFailed))
        {
            return;
        }

        Application.Exit();

        void UpdateFailed()
        {
            SetupGuard.Enter();
            CheckForUpdatesEnabled = true;
        }
    }

    private bool OpenSiteOnError(string message, Action? beforeAction = null)
    {
        if (!_updateManager.Failed)
        {
            return false;
        }

        beforeAction?.Invoke();

        if (ShowConfirmationMessageBox(message, exception: _updateManager.Exception))
        {
            OpenDownloadPage();
        }

        return true;
    }

    private void OpenDownloadPage() =>
        Explorer.ShellExecute(_updateManager.DownloadPageUrl);

    private bool WaitIdle(EventHandler eventHandler)
    {
        if (Model.IsRunning || ModalGuard.IsEntered)
        {
            return true;
        }

        UnregisterIdleHandler(eventHandler);

        return false;
    }

    private void RegisterIdleHandler(EventHandler eventHandler, bool unregisterFirst = false)
    {
        if (unregisterFirst)
        {
            UnregisterIdleHandler(eventHandler);
        }
        this.InvokeIfNeeded(() => Application.Idle += eventHandler);
    }

    // ReSharper disable once IdentifierTypo
    private void UnregisterIdleHandler(EventHandler eventHandler) =>
        this.InvokeIfNeeded(() => Application.Idle -= eventHandler);
}
