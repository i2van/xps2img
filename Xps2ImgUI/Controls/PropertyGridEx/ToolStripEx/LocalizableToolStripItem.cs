using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx.ToolStripEx;

internal sealed class LocalizableToolStripItem : ILocalizableToolStripItem
{
    private readonly ToolStripItem _toolStripItem;

    private readonly Func<string>? _updateText;
    private readonly Func<string>? _updateToolTipText;

    public LocalizableToolStripItem(ToolStripItem toolStripItem, Func<string>? updateText = null, Func<string>? updateToolTipText = null)
    {
        Debug.Assert(toolStripItem is not null);
        
        _toolStripItem = toolStripItem;
        _updateText = updateText;
        _updateToolTipText = updateToolTipText;

        RefreshLocalization();
    }

    public void RefreshLocalization()
    {
        if (_updateText is not null)
        {
            _toolStripItem.Text = _updateText();
        }

        if (_updateToolTipText is not null)
        {
            _toolStripItem.ToolTipText = _updateToolTipText();
        }
    }
}
