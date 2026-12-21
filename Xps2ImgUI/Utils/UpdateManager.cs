using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.AccessControl;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;

using Xps2Img.Shared.Localization;
using Xps2Img.Shared.Utils.System;

using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.Interfaces;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Utils
{
    public partial class UpdateManager : IUpdateManager
    {
        public const string ManualCheckUrl      = DownloadRootUrl;
        public const string ManualDownloadUrl   = DownloadRootUrl;

        private const string RootUrl            = "https://sourceforge.net/projects/xps2img/";
        private const string FilesUrl           = RootUrl  + "files/";
        private const string DownloadRootUrl    = FilesUrl;
        private const string DownloadPostfix    = "/download";

        internal const string SetupDownload     = "Xps2ImgSetup-{0}.exe";

        private static readonly string DownloadFolder =
            $"xps2img-update-{Guid.NewGuid().ToString().Split("-".ToCharArray()).First()}";

        // ReSharper disable once StringLiteralTypo
        private static readonly string SetupCommandLineArguments =
            $@"/dir=""{AssemblyInfo.ApplicationFolder}"" /update /silent /nocancel {GetPortableArguments("/portable", "/tasks=\"\"")} /lang={{0}}";

        private static string GetPortableArguments(params string[] arguments) =>
            string.Join(" ", arguments.Select(s => SettingsManager.IsPortable ? s : string.Empty).ToArray()).Trim();

        public bool HasUpdate => _hasUpdate;

        public string WhatsNew => _whatsNew;

        public bool Failed => _exception != null;

        public bool Silent { get; private set; }

        public Exception Exception => _exception;

        public bool IsDownloadCancelled
        {
            get => _isDownloadCancelled;
            private set => _isDownloadCancelled = value;
        }

        public event EventHandler CheckCompleted;
        public event EventHandler InstallationLaunched;
        public event AsyncCompletedEventHandler DownloadFileCompleted;
        public event ProgressChangedEventHandler DownloadProgressChanged;

        public static IUpdateManager Create()
        {
            #if STUB_UPDATEMANAGER
               #warning *** STUB USED *** Stubs.UpdateManager
               return new Stubs.UpdateManager();
            #else
                return new UpdateManager();
            #endif
        }

        private UpdateManager() =>
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;

        public void CheckAsync(string version, bool silent = false)
        {
            Silent = silent;
            ThreadPool.QueueUserWorkItem(_ => Check(version));
        }

        public void DownloadAsync() =>
            ThreadPool.QueueUserWorkItem(_ => DownloadAsyncInternal());

        public void CancelDownload() =>
            IsDownloadCancelled = true;

        public void InstallAsync() =>
            ThreadPool.QueueUserWorkItem(_ => Install());

        private void Check(string version)
        {
            _useProxy = true;
            CheckInternal(version);

            if (Failed)
            {
                Thread.Sleep(1000);

                _useProxy = false;
                CheckInternal(version);
            }

            if (Failed)
            {
                _useProxy = false;
            }

            CheckCompleted?.Invoke(this, EventArgs.Empty);
        }

        private void CheckInternal(string version)
        {
            _hasUpdate = false;
            _downloadUrl = null;
            _exception = null;
            _whatsNew = null;

            try
            {
                using (var webClient = CreateWebClient())
                {
                    var page = Encoding.UTF8.GetString(webClient.DownloadData(FilesUrl + GetNoCacheQueryString()));

                    var versionMatch = VersionRegex().Match(page);
                    if (!versionMatch.Success)
                    {
                        throw new InvalidDataException();
                    }

                    var newVersion = versionMatch.Groups["version"].Value;
                    if (CompareVersions(version, newVersion) < 0)
                    {
                        _hasUpdate = true;
                        _downloadedFile = string.Format(SetupDownload, newVersion);
                        _downloadUrl = DownloadRootUrl + _downloadedFile + DownloadPostfix + GetNoCacheQueryString();

                        _whatsNew = GetWhatsNew(page, version);
                    }
                }
            }
            catch (Exception ex)
            {
                _exception = ex;
            }

            string GetNoCacheQueryString() => "?nocache=" + Environment.TickCount;
        }

        [GeneratedRegex(@"xps2img(?:|setup)-(?<version>(?:\d+\.){3}\d+)", RegexOptions.IgnoreCase)]
        private static partial Regex VersionRegex();

        [GeneratedRegex(@"(\S+)\s+(\d{4}/\d{2}/\d{2})")]
        private static partial Regex WhatsNewDateRegex();

        [GeneratedRegex(@"\[.\]\s*")]
        private static partial Regex WhatsNewBulletRegex();

        private static string GetWhatsNew(string page, string version)
        {
            try
            {
                var match = new Regex(@"(?:\d+\.){3}\d+\s+(?:\d{4}/\d{2}/\d{2})[\s\S]+?(?=(?:%VERSION%)|\<)".Replace("%VERSION%", Regex.Escape(version))).Match(page);

                if (!match.Success)
                {
                    return string.Empty;
                }

                return WhatsNewDateRegex().Replace(WhatsNewBulletRegex().Replace(HttpUtility.HtmlDecode(match.Value), Resources.Strings.WhatsNewBullet),
                                    m => string.Format(CultureInfo.InvariantCulture, Resources.Strings.WhatsNewDateFormat, m.Groups[1].Value, DateTime.ParseExact(m.Groups[2].Value, "yyyy'/'MM'/'dd", null))
                );
            }
            catch
            {
                return string.Empty;
            }
        }

        private class UpdateWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                if (!(base.GetWebRequest(address) is HttpWebRequest httpWebRequest))
                {
                    return null;
                }

                httpWebRequest.AllowAutoRedirect = true;
                httpWebRequest.AutomaticDecompression = DecompressionMethods.Deflate | DecompressionMethods.GZip;

                httpWebRequest.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip,deflate");

                return httpWebRequest;
            }
        }

        private WebClient CreateWebClient() =>
            new UpdateWebClient { Proxy = GetProxy() };

        private void DownloadAsyncInternal()
        {
            using (var webClient = CreateWebClient())
            {
                webClient.DownloadFileCompleted += WebClientDownloadFileCompleted;
                webClient.DownloadProgressChanged += WebClientDownloadProgressChanged;

                try
                {
                    if (!HasUpdate || string.IsNullOrEmpty(_downloadUrl))
                    {
                        throw new InvalidOperationException("DownloadUrl is not set.");
                    }

                    webClient.Proxy = GetProxy();

                    var downloadFolder = Path.Combine(Path.GetTempPath(), DownloadFolder);
                    Directory.CreateDirectory(downloadFolder);

                    // ReSharper disable AssignNullToNotNullAttribute
                    _downloadedFile = Path.Combine(downloadFolder, _downloadedFile);
                    // ReSharper restore AssignNullToNotNullAttribute

                    IsDownloadCancelled = false;

                    // ReSharper disable once AssignNullToNotNullAttribute
                    webClient.DownloadFileAsync(new Uri(_downloadUrl), _downloadedFile);
                }
                catch (Exception ex)
                {
                    webClient.DownloadFileCompleted -= WebClientDownloadFileCompleted;
                    webClient.DownloadProgressChanged -= WebClientDownloadProgressChanged;

                    try
                    {
                        File.Delete(_downloadedFile);
                    }
                    catch
                    {
                        // Ignored.
                    }
                    _exception = ex;
                }
            }
        }
        
        private void WebClientDownloadFileCompleted(object sender, AsyncCompletedEventArgs args)
        {
            var webClient = (WebClient) sender;

            webClient.DownloadFileCompleted -= WebClientDownloadFileCompleted;
            webClient.DownloadProgressChanged -= WebClientDownloadProgressChanged;

            webClient.Dispose();

            _exception = args.Error;

            DownloadFileCompleted?.Invoke(this, args);
        }

        private void WebClientDownloadProgressChanged(object sender, DownloadProgressChangedEventArgs args)
        {
            if (IsDownloadCancelled)
            {
                ((WebClient)sender).CancelAsync();
                return;
            }

            DownloadProgressChanged?.Invoke(this, args);
        }

        private void Install()
        {
            try
            {
                if (string.IsNullOrEmpty(_downloadedFile))
                {
                    throw new InvalidOperationException("Downloaded file is not found.");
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
            var requireAdmin = !IsDirectoryWritableForCurrentUser(AssemblyInfo.ApplicationFolder);
            // ReSharper disable once StringLiteralTypo
            Explorer.ShellExecute(setup, requireAdmin, string.Format(SetupCommandLineArguments, LocalizationManager.CurrentUICulture.Name), requireAdmin ? "runas" : null);
        }

        private static readonly char[] VersionSeparator = { '.' };

        private static int CompareVersions(string version, string newVersion)
        {
            var v1 = version.Split(VersionSeparator);
            var v2 = newVersion.Split(VersionSeparator);

            if (v1.Length != v2.Length)
            {
                throw new InvalidOperationException("Version formats differ.");
            }

            return v1.Select((t, i) => Convert.ToInt32(t) - Convert.ToInt32(v2[i])).FirstOrDefault(diff => diff != 0);
        }

        private static bool IsDirectoryWritableForCurrentUser(string path)
        {
            try
            {
                var writeAllow = false;
                var writeDeny = false;

                var accessRules = new DirectoryInfo(path).GetAccessControl().GetAccessRules(true, true, typeof(System.Security.Principal.NTAccount));

                foreach (var rule in accessRules.Cast<FileSystemAccessRule>().Where(rule => (FileSystemRights.Write & rule.FileSystemRights) == FileSystemRights.Write))
                {
                    switch (rule.AccessControlType)
                    {
                        case AccessControlType.Allow:
                            writeAllow = true;
                            break;
                        case AccessControlType.Deny:
                            writeDeny = true;
                            break;
                    }
                }

                return writeAllow && !writeDeny;
            }
            catch
            {
                return false;
            }
        }

        private IWebProxy GetProxy()
        {
            if (!_useProxy)
            {
                return null;
            }

            var proxy = WebRequest.GetSystemWebProxy();
            proxy.Credentials = CredentialCache.DefaultCredentials;
            return proxy;
        }

        private volatile bool _useProxy;
        private volatile bool _hasUpdate;
        private volatile bool _isDownloadCancelled;

        private volatile Exception _exception;

        private volatile string _downloadUrl;
        private volatile string _downloadedFile;

        private volatile string _whatsNew;
    }
}
