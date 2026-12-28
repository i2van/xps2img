using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.Data;

internal readonly record struct MenuItemDescriptor
{
    public Func<string>? Title { get; }
    public EventHandler? Command { get; }

    private Func<bool>? CheckedGetter { get; }
    private Action<bool>? CheckedSetter { get; }
    private Func<bool>? EnabledGetter { get; }

    public MenuItemDescriptor(Func<string>? title = null, Action? command = null, Func<bool>? checkedGetter = null, Action<bool>? checkedSetter = null, Func<bool>? enabledGetter = null)
    {
        Title = title;
        Command = command is not null ? new EventHandler(delegate { command(); }) : null;
        CheckedGetter = checkedGetter;
        CheckedSetter = checkedSetter;
        EnabledGetter = enabledGetter;
    }

    [MemberNotNullWhen(false, nameof(Title))]
    public bool IsSeparator =>
        Title is null;

    [MemberNotNullWhen(true, nameof(CheckedGetter))]
    public bool Checkable =>
        CheckedGetter is not null;

    private bool HasCommand =>
        Command is not null;

    public bool Enabled =>
        IsSeparator || ((HasCommand || CheckedSetter is not null) && EnabledGetter?.Invoke() != false);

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
        Debug.Assert(toolStripMenuItem is not null, "ToolStripMenuItem type expected");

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

        toolStripMenuItem.CheckedChanged += delegate { checkedSetter!(toolStripMenuItem.Checked); };
    }

}
