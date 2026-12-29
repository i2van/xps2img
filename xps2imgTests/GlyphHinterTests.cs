using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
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
    public async Task Hint_DoesNotMoveBoundsFarFromLine()
    {
        const float top = 1.4f;

        using var path = new GraphicsPath();
        // Line is moved up.
        path.AddRectangle(new RectangleF(5 * CellSize, 6 * CellSize, 6 * CellSize, CellSize));
        path.AddPolygon([new PointF(12, top), new PointF(23, 12), new PointF(12, 23), new PointF(1, 12)]);

        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);

        await Assert.That(hintedPath.GetBounds().Top).IsEqualTo(top).Within(0.001f);
    }

    [Test]
    public async Task Hint_KeepsRepeatedPartsEqual()
    {
        const int   glyphSize = 18;
        const float cellSize  = glyphSize / 16f;
        const float offset    = 2.125f;

        using var path = new GraphicsPath();

        // Squares with the text lines like in the list icon.
        for (var i = 0; i < 3; i++)
        {
            var top = offset + i * 5 * cellSize;
            path.AddRectangle(new RectangleF(offset, top, 4 * cellSize, 4 * cellSize));
            // Hole has the opposite direction.
            path.AddPolygon(
            [
                new PointF(offset + cellSize, top + cellSize), new PointF(offset + cellSize, top + 3 * cellSize),
                new PointF(offset + 3 * cellSize, top + 3 * cellSize), new PointF(offset + 3 * cellSize, top + cellSize)
            ]);
            path.AddRectangle(new RectangleF(offset + 5 * cellSize, top + cellSize, 9 * cellSize, cellSize));
        }

        using var hintedPath = GlyphHinter.Hint(path, glyphSize);
        var points = hintedPath.PathPoints;

        // Square, hole and line have 4 points each.
        for (var i = 0; i < 3; i++)
        {
            var (topLeft, bottomRight) = (points[i * 12], points[i * 12 + 2]);

            await Assert.That(topLeft).IsEqualTo(new PointF(2, 2 + i * 6));
            await Assert.That(bottomRight).IsEqualTo(new PointF(6, 6 + i * 6));
        }
    }

    [Test]
    public async Task Hint_AlignsDotToWholePixels()
    {
        using var path = new GraphicsPath();
        path.AddRectangle(new RectangleF(5 * CellSize, CellSize, CellSize, 9 * CellSize));
        path.AddEllipse(7.7f, 17.6f, 2, 2);

        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);
        var dot = hintedPath.PathPoints[4..];

        await Assert.That(dot.Min(static point => point.X)).IsEqualTo(8).Within(0.001f);
        await Assert.That(dot.Min(static point => point.Y)).IsEqualTo(18).Within(0.001f);
    }

    [Test]
    public async Task Hint_DoesNotAlignHoleAsDot()
    {
        using var path = new GraphicsPath();
        // The same line is around the hole.
        path.AddRectangle(new RectangleF(5 * CellSize, 5 * CellSize, 3 * CellSize, 3 * CellSize));
        path.AddPolygon(
        [
            new PointF(6 * CellSize, 6 * CellSize), new PointF(6 * CellSize, 7 * CellSize),
            new PointF(7 * CellSize, 7 * CellSize), new PointF(7 * CellSize, 6 * CellSize)
        ]);

        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);
        var points = hintedPath.PathPoints;

        // All sides of the hole are aligned, i.e., it is not just moved.
        await Assert.That(points[4..].All(static point => point.X == MathF.Round(point.X) && point.Y == MathF.Round(point.Y))).IsTrue();
    }

    [Test]
    public async Task Hint_AlignsSolidGlyphToWholePixels()
    {
        using var path = new GraphicsPath();
        path.AddRectangle(new RectangleF(5.3f, 5.3f, 14.4f, 14.4f));

        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);

        await Assert.That(hintedPath.GetBounds()).IsEqualTo(new RectangleF(5, 5, 15, 15));
    }

    [Test]
    public async Task Hint_SupportsEmptyGlyph()
    {
        using var path = new GraphicsPath();
        using var hintedPath = GlyphHinter.Hint(path, GlyphSize);

        await Assert.That(hintedPath.PointCount).IsEqualTo(0);
    }
}
