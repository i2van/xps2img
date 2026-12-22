using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.Data;

internal readonly record struct MenuItemDescriptor
{
    public Func<string> Title { get; }
    public EventHandler Command { get; }

    private Func<bool> CheckedGetter { get; }
    private Action<bool> CheckedSetter { get; }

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

    private bool HasCommand =>
        Command != null;

    public bool Enabled =>
        IsSeparator || HasCommand || CheckedSetter != null;

    public void SetupChecked(ToolStripItem toolStripItem)
    {
        if (!Checkable)
        {
            return;
        }

        // Struct instance members cannot be captured.
        var checkedGetter = CheckedGetter;
        var checkedSetter = CheckedSetter;

        var toolStripMenuItem = toolStripItem as ToolStripMenuItem;
        Debug.Assert(toolStripMenuItem != null, "ToolStripMenuItem type expected");

        toolStripMenuItem.CheckOnClick = true;

        if (toolStripMenuItem.Owner is ContextMenuStrip)
        {
            toolStripMenuItem.Checked = checkedGetter();
        }
        else
        {
            if (toolStripMenuItem.Owner is ToolStripDropDown toolStripDropDown)
            {
                toolStripDropDown.Opening += delegate { toolStripMenuItem.Checked = checkedGetter(); };
            }
            else
            {
                Debug.Fail("ToolStripMenuItem owner should be either ContextMenuStrip or ToolStripDropDown");
            }
        }

        toolStripMenuItem.CheckedChanged += delegate { checkedSetter(toolStripMenuItem.Checked); };
    }

}
