using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.Data
{
    public class MenuItemDescriptor
    {
        public Func<string> Title { get; }
        public EventHandler Command { get; }

        public Func<bool> CheckedGetter { get; }
        public Action<bool> CheckedSetter { get; }

        public MenuItemDescriptor(Func<string> title = null, Action command = null, Func<bool> checkedGetter = null, Action<bool> checkedSetter = null)
        {
            Title = title;
            Command = command != null ? new EventHandler(delegate { command(); }) : null;
            CheckedGetter = checkedGetter;
            CheckedSetter = checkedSetter;
        }

        public bool IsSeparator =>
            Title == null;

        public bool Checkable =>
            CheckedGetter != null;

        public bool HasCommand =>
            Command != null;

        public bool Enabled =>
            IsSeparator || HasCommand || CheckedSetter != null;

        public void SetupChecked(ToolStripItem toolStripItem)
        {
            if (!Checkable)
            {
                return;
            }

            var toolStripMenuItem = toolStripItem as ToolStripMenuItem;
            Debug.Assert(toolStripMenuItem != null, "ToolStripMenuItem type expected");

            toolStripMenuItem.CheckOnClick = true;

            if (toolStripMenuItem.Owner is ContextMenuStrip)
            {
                toolStripMenuItem.Checked = CheckedGetter();
            }
            else
            {
                if (toolStripMenuItem.Owner is ToolStripDropDown toolStripDropDown)
                {
                    toolStripDropDown.Opening += delegate { toolStripMenuItem.Checked = CheckedGetter(); };
                }
                else
                {
                    Debug.Fail("ToolStripMenuItem owner should be either ContextMenuStrip or ToolStripDropDown");
                }
            }

            toolStripMenuItem.CheckedChanged += delegate { CheckedSetter(toolStripMenuItem.Checked); };
        }

    }
}