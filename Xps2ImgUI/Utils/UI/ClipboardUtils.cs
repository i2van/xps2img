using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Xps2ImgUI.Utils.UI
{
    public static class ClipboardUtils
    {
        private const int RetryTimes = 10;
        private const int RetryDelayMilliseconds = 100;

        public static void CopyToClipboard(Func<string> messageFunc) =>
            CopyToClipboard(messageFunc());

        public static void CopyToClipboard(string str)
        {
            if (string.IsNullOrEmpty(str))
            {
                return;
            }

            if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
            {
                SetClipboardText(str);
                return;
            }

            // Clipboard requires STA; unhandled exceptions might be reported from worker threads.
            var thread = new Thread(() => SetClipboardText(str));
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
        }

        private static void SetClipboardText(string str)
        {
            try
            {
                Clipboard.SetDataObject(str, true, RetryTimes, RetryDelayMilliseconds);
            }
            catch (ExternalException)
            {
                // Clipboard is still in use by another process.
            }
        }
    }
}
