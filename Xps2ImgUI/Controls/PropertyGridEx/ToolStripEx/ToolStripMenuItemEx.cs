using System;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx.ToolStripEx;

internal sealed class ToolStripMenuItemEx : ToolStripMenuItem, ILocalizableToolStripItem
{
    private readonly LocalizableToolStripItem _localizableToolStripItem;

    public ToolStripMenuItemEx(Func<string>? updateText, Func<string>? updateToolTipText = null)
    {
        // Menu uses image size of the toolbar, so check mark is misplaced if it is larger than the default one.
        ImageScaling = ToolStripItemImageScaling.None;

        _localizableToolStripItem = new LocalizableToolStripItem(this, updateText, updateToolTipText);
    }

    public void RefreshLocalization() =>
        _localizableToolStripItem.RefreshLocalization();
}
