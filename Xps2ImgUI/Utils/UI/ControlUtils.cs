using System;
using System.Windows.Forms;

namespace Xps2ImgUI.Utils.UI;

internal static class ControlUtils
{
    extension(Control control)
    {
        public void InvokeIfNeeded(Action action)
        {
            if (control.InvokeRequired)
            {
                control.BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
    }
}
