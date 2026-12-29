using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Controls.PropertyGridEx;

internal partial class PropertyGridEx
{
    private readonly Dictionary<ToolStripItem, string> _glyphs = new();

    public void SetGlyph(ToolStripItem toolStripItem, string glyph)
    {
        _glyphs[toolStripItem] = glyph;
        UpdateGlyphImage(toolStripItem, glyph);
    }

    private void InitGlyphs()
    {
        // Built-in sort buttons always go first.
        SetGlyph(_toolStrip.Items[0], Glyphs.Categorized);
        SetGlyph(_toolStrip.Items[1], Glyphs.Alphabetical);

        _toolStrip.DpiChangedAfterParent += delegate { UpdateGlyphImages(); };
    }

    private void UpdateGlyphImages()
    {
        foreach (var (toolStripItem, glyph) in _glyphs)
        {
            UpdateGlyphImage(toolStripItem, glyph);
        }
    }

    private void UpdateGlyphImage(ToolStripItem toolStripItem, string glyph)
    {
        var oldImage = toolStripItem.Image;

        toolStripItem.Image = Glyphs.CreateImage(glyph, _toolStrip.ImageScalingSize, LogicalToDeviceUnits(LogicalGlyphMargin), _toolStrip.ForeColor);

        oldImage?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        // Toolbar items do not dispose their images.
        var images = disposing ? _glyphs.Keys.Select(static toolStripItem => toolStripItem.Image).ToArray() : [];

        base.Dispose(disposing);

        foreach (var image in images)
        {
            image?.Dispose();
        }

        if (disposing)
        {
            _glyphs.Clear();
        }
    }
}