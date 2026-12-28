using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Controls;

internal sealed class RichTextBoxEx : RichTextBox
{
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Win32Utils.Messages.WM_CONTEXTMENU)
        {
            Focus();
            ApplyContextMenu();
        }

        base.WndProc(ref m);
    }

    private void ApplyContextMenu()
    {
        if (ContextMenuStrip is null)
        {
            ContextMenuStrip = new ContextMenuStrip();
            ContextMenuStrip.KeepOpenOnCheck();
        }

        if (ContextMenuStripGetter is not null)
        {
            ContextMenuStrip.Items.Clear();
            ContextMenuStrip.Items.AddRange(ContextMenuStripGetter().Items.Cast<ToolStripItem>().ToArray());
        }

        if (ToolStripRendererGetter is not null)
        {
            ContextMenuStrip.Renderer = ToolStripRendererGetter();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ToolStripRenderer?>? ToolStripRendererGetter { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ContextMenuStrip>? ContextMenuStripGetter { get; set; }
}
