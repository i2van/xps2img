using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;

using Xps2ImgUI.Utils.UI;

namespace Xps2ImgTests;

public sealed class GlyphHinterTests
{
    // Glyph cell is 1.5625 pixels.
    private const int   GlyphSize = 25;
    private const float CellSize  = GlyphSize / 16f;

    [Test]
    public async Task Hint_AlignsLineToWholePixels()
    {
        using var path = new GraphicsPath();
        path.AddRectangle(new RectangleF(5 * CellSize, CellSize, 10 * CellSize, CellSize));

        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);
        var bounds = hintedPath.GetBounds();

        await Assert.That(bounds.Top).IsEqualTo(1);
        await Assert.That(bounds.Bottom).IsEqualTo(3);
    }

    [Test]
    public async Task Hint_KeepsGlyphInsideImage()
    {
        using var path = new GraphicsPath();
        // Line is moved up, so the bullet, which starts at the image edge, would be moved outside.
        path.AddRectangle(new RectangleF(5 * CellSize, CellSize, 10 * CellSize, CellSize));
        path.AddRectangle(new RectangleF(0, 0, 3 * CellSize, 3 * CellSize));

        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);

        await Assert.That(hintedPath.GetBounds().Top).IsEqualTo(0);
    }

    [Test]
    public async Task Hint_SupportsEmptyGlyph()
    {
        using var path = new GraphicsPath();
        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);

        await Assert.That(hintedPath.PointCount).IsEqualTo(0);
    }
}
