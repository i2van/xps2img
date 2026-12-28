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

    extension(ToolStripDropDown toolStripDropDown)
    {
        public void KeepOpenOnCheck()
        {
            var isCheckableItemClicked = false;

            // Menu is reused, so it is subscribed each time it is opened. Closing is raised for the menu kept open as well.
            toolStripDropDown.Opened += delegate
            {
                // Opened is raised again if the opened menu is shown at another position.
                Unsubscribe();

                toolStripDropDown.ItemClicked += OnItemClicked;
                toolStripDropDown.Closing += OnClosing;
            };

            toolStripDropDown.Closed += delegate { Unsubscribe(); };

            void Unsubscribe()
            {
                toolStripDropDown.ItemClicked -= OnItemClicked;
                toolStripDropDown.Closing -= OnClosing;
            }

            // Raised before Closing.
            void OnItemClicked(object? sender, ToolStripItemClickedEventArgs e) =>
                isCheckableItemClicked = e.ClickedItem is ToolStripMenuItem { CheckOnClick: true };

            void OnClosing(object? sender, ToolStripDropDownClosingEventArgs e)
            {
                e.Cancel |= isCheckableItemClicked && e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
                isCheckableItemClicked = false;
            }
        }
    }
}
