using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace Xps2ImgUI.Utils.UI;

// Aligns horizontal and vertical lines of the glyph to the whole pixels as GDI+ blurs them for all sizes but the ones icon font is designed for.
internal static class GlyphHinter
{
    // Icon fonts are designed on 16x16 grid with the lines of one cell width.
    private const int GridSize = 16;

    private const float MaxLineWidth  = 1.5f;
    private const float MinEdgeLength = 0.2f;
    private const float EdgeTolerance = 0.02f;

    private const float BoundsTolerance = 0.02f;

    // Lines of the same width should not be rounded differently, e.g., 2.5 pixels ones.
    private const float RoundingBias = 0.03f;

    // Length is positive for the edge which starts line and negative for the one which ends it.
    private readonly record struct Edge(float Position, float Length);

    private readonly record struct Line(float Start, float End, float Length);

    private readonly record struct HintedLine(Line Line, float Start, float End);

    private readonly record struct Anchor(float From, float To);

    public static GraphicsPath Hint(GraphicsPath path, float glyphSize)
    {
        // GraphicsPath cannot be created from the empty arrays.
        if (path.PointCount == 0)
        {
            return new GraphicsPath(path.FillMode);
        }

        var points = path.PathPoints;
        var types = path.PathTypes;
        var cellSize = glyphSize / GridSize;
        var bounds = GetBounds(path);

        float[] xs = [.. points.Select(static point => point.X)];
        float[] ys = [.. points.Select(static point => point.Y)];

        // Outline is clockwise, so the left edge goes up and the top one goes right.
        var hintedXs = HintAxis(xs, ys, -1, bounds.Left, bounds.Right);
        var hintedYs = HintAxis(ys, xs, 1, bounds.Top, bounds.Bottom);

        PointF[] hintedPoints = [.. hintedXs.Zip(hintedYs, static (x, y) => new PointF(x, y))];

        return new GraphicsPath(hintedPoints, types, path.FillMode);

        IEnumerable<float> HintAxis(float[] positions, float[] crossPositions, int startDirection, float min, float max)
        {
            var anchors = AddBounds(GetAnchors(GetLines(GetEdges(positions, crossPositions, types, startDirection, cellSize), cellSize)), min, max);
            return positions.Select(position => Move(position, anchors));
        }
    }

    // Unlike the bounds of the original path does not include control points of the curves.
    private static RectangleF GetBounds(GraphicsPath path)
    {
        using var flattenedPath = (GraphicsPath)path.Clone();
        flattenedPath.Flatten(null, BoundsTolerance);
        return flattenedPath.GetBounds();
    }

    private static List<Edge> GetEdges(float[] positions, float[] crossPositions, byte[] types, int startDirection, float cellSize)
    {
        var edges = new List<Edge>();
        var figureStart = 0;

        for (var i = 0; i < positions.Length; i++)
        {
            if (IsFigureStart(i))
            {
                figureStart = i;
            }

            var next = i + 1 == positions.Length || IsFigureStart(i + 1) ? figureStart : i + 1;
            var length = (crossPositions[next] - crossPositions[i]) * startDirection;

            // Control points are used as well to align the outermost points of the curves.
            if (Math.Abs(positions[next] - positions[i]) < EdgeTolerance * cellSize && Math.Abs(length) > MinEdgeLength * cellSize)
            {
                edges.Add(new Edge(positions[i], length));
            }
        }

        return edges;

        bool IsFigureStart(int index) =>
            (types[index] & (byte)PathPointType.PathTypeMask) == (byte)PathPointType.Start;
    }

    private static List<Line> GetLines(List<Edge> edges, float cellSize)
    {
        var starts = GroupEdges(edges.Where(static edge => edge.Length > 0));
        var ends = GroupEdges(edges.Where(static edge => edge.Length < 0));
        var lines = new List<Line>();

        foreach (var start in starts)
        {
            var end = ends.FirstOrDefault(edge => edge.Position > start.Position);
            if (end != default && end.Position - start.Position < MaxLineWidth * cellSize)
            {
                lines.Add(new Line(start.Position, end.Position, Math.Min(start.Length, -end.Length)));
            }
        }

        return lines;

        List<Edge> GroupEdges(IEnumerable<Edge> edgesToGroup) =>
        [
            .. edgesToGroup
                .GroupBy(edge => MathF.Round(edge.Position / cellSize * GridSize))
                .Select(static group => new Edge(group.Average(static edge => edge.Position), group.Sum(static edge => edge.Length)))
                .OrderBy(static edge => edge.Position)
        ];
    }

    private static Anchor[] GetAnchors(List<Line> lines)
    {
        var hintedLines = new List<HintedLine>();

        // The longest lines are the most visible ones, so the others should not move them.
        foreach (var line in lines.OrderByDescending(static line => line.Length))
        {
            var width = Math.Max(1, MathF.Round(line.End - line.Start - RoundingBias));
            var start = MathF.Round((line.Start + line.End - width) / 2);
            var end = start + width;

            // Lines should neither overlap nor touch each other.
            if (hintedLines.All(hinted => line.End < hinted.Line.Start && end < hinted.Start || line.Start > hinted.Line.End && start > hinted.End))
            {
                hintedLines.Add(new HintedLine(line, start, end));
            }
        }

        return
        [
            .. hintedLines
                .OrderBy(static hinted => hinted.Start)
                .SelectMany(static hinted => (Anchor[])[new Anchor(hinted.Line.Start, hinted.Start), new Anchor(hinted.Line.End, hinted.End)])
        ];
    }

    // The outermost points follow the nearest line but should not leave the pixels they are in, otherwise glyph is clipped by the image.
    private static Anchor[] AddBounds(Anchor[] anchors, float min, float max)
    {
        if (anchors.Length == 0)
        {
            return anchors;
        }

        var (first, last) = (anchors[0], anchors[^1]);

        return
        [
            .. min < first.From ? (Anchor[])[new Anchor(min, Math.Max(min + first.To - first.From, MathF.Floor(min + BoundsTolerance)))] : [],
            .. anchors,
            .. max > last.From ? (Anchor[])[new Anchor(max, Math.Min(max + last.To - last.From, MathF.Ceiling(max - BoundsTolerance)))] : []
        ];
    }

    // Points between the anchors are moved proportionally.
    private static float Move(float position, Anchor[] anchors)
    {
        if (anchors.Length == 0)
        {
            return position;
        }

        var index = Array.FindIndex(anchors, anchor => anchor.From >= position);
        if (index <= 0)
        {
            var anchor = index == 0 ? anchors[0] : anchors[^1];
            return position + anchor.To - anchor.From;
        }

        var (previous, next) = (anchors[index - 1], anchors[index]);
        return previous.To + (position - previous.From) * (next.To - previous.To) / (next.From - previous.From);
    }
}
