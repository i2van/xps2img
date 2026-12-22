using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx.ToolStripEx;

internal sealed class LocalizableToolStripItem : ILocalizableToolStripItem
{
    private readonly ToolStripItem _toolStripItem;

    private readonly Func<string>? _updateText;
    private readonly Func<string>? _updateToolTipText;
    private readonly Func<Image>?  _updateImage;

    public LocalizableToolStripItem(ToolStripItem toolStripItem, Func<string>? updateText = null, Func<string>? updateToolTipText = null, Func<Image>? updateImage = null)
    {
        Debug.Assert(toolStripItem is not null);
        
        _toolStripItem = toolStripItem;
        _updateText = updateText;
        _updateToolTipText = updateToolTipText;
        _updateImage = updateImage;

        RefreshLocalization();
    }

    public void RefreshLocalization()
    {
        if (_updateImage is not null)
        {
            _toolStripItem.Image = _updateImage();
        }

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
