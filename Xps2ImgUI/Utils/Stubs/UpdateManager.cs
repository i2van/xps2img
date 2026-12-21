using System;
using System.ComponentModel;
using System.IO;

using Xps2Img.Shared.Utils.System;
using Xps2ImgUI.Utils.Interfaces;

namespace Xps2ImgUI.Utils.Stubs
{
    public class UpdateManager : IUpdateManager
    {
        public bool HasUpdate => true;

        public string WhatsNew => "New update is here!";

        public bool Failed => false;

        public bool Silent => false;

        public Exception Exception => null;

        public bool IsDownloadCancelled => false;

        public event EventHandler CheckCompleted;
        public event EventHandler InstallationLaunched;
        public event AsyncCompletedEventHandler DownloadFileCompleted;
        public event ProgressChangedEventHandler DownloadProgressChanged;

        internal UpdateManager()
        {
        }

        public void CheckAsync(string version, bool silent = false) =>
            CheckCompleted?.Invoke(this, EventArgs.Empty);

        public void DownloadAsync()
        {
            DownloadProgressChanged?.Invoke(this, new ProgressChangedEventArgs(100, null));
            DownloadFileCompleted?.Invoke(this, new AsyncCompletedEventArgs(null, false, null));
        }

        public void CancelDownload()
        {
        }

        public void InstallAsync()
        {
            Utils.UpdateManager.CheckAccessAndInstall(Path.Combine(AssemblyInfo.ApplicationFolder, string.Format(Utils.UpdateManager.SetupDownload, Utils.UpdateManager.Architecture, AssemblyInfo.FileVersion)));
            InstallationLaunched?.Invoke(this, EventArgs.Empty);
        }
    }
}
