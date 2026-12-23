using System;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx.ToolStripEx;

internal sealed class ToolStripSplitButtonEx : ToolStripSplitButton, ILocalizableToolStripItem
{
    private readonly LocalizableToolStripItem _localizableToolStripItem;

    public ToolStripSplitButtonEx(Func<string>? updateText = null, Func<string>? updateToolTipText = null) =>
        _localizableToolStripItem = new LocalizableToolStripItem(this, updateText, updateToolTipText);

    public void RefreshLocalization() =>
        _localizableToolStripItem.RefreshLocalization();
}
