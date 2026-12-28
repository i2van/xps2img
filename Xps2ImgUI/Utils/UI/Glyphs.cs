using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

using Microsoft.Win32;

namespace Xps2ImgUI.Utils.UI;

// Unicode characters of the Windows icon fonts. Only those present in both fonts should be used.
internal static class Glyphs
{
    public const string Categorized     = "\uE71D"; // AllApps
    public const string Alphabetical    = "\uE8CB"; // Sort
    public const string Reset           = "\uE75C"; // EraseTool
    public const string LoadSettings    = "\uED25"; // OpenFolderHorizontal
    public const string BrowseImages    = "\uE8B9"; // Picture
    public const string ShowCommandLine = "\uE756"; // CommandPrompt
    public const string HideCommandLine = "\uE737"; // Favicon, i.e., empty window
    public const string Preferences     = "\uE713"; // Settings
    public const string Help            = "\uE9CE"; // Unknown, i.e., circled question mark
    public const string Play            = "\uF5B0"; // PlaySolid
    public const string Stop            = "\uE73B"; // CheckboxFill, i.e., solid square

    // Windows 11 and Windows 10.
    private static readonly string[] FontFamilies = ["Segoe Fluent Icons", "Segoe MDL2 Assets"];

    private static readonly string FontFamilyName =
        FontFamilies.FirstOrDefault(static name => FontFamily.Families.Any(family => family.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) ?? FontFamilies[^1];

    public static Bitmap CreateImage(string glyph, Size size, Color color)
    {
        var bitmap = new Bitmap(size.Width, size.Height);

        using var graphics = Graphics.FromImage(bitmap);
        using var path = CreateGlyphPath(glyph, size, Math.Min(size.Width, size.Height));
        using var brush = new SolidBrush(color);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.FillPath(brush, path);

        return bitmap;
    }

    private static Bitmap CreateTileImage(string glyph, Size size, Color color, Color backColor)
    {
        const float glyphScale  = 0.75f;
        const int   cornerScale = 4;

        var bitmap = new Bitmap(size.Width, size.Height);
        var side = Math.Min(size.Width, size.Height);

        using var graphics = Graphics.FromImage(bitmap);
        using var backBrush = new SolidBrush(backColor);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.FillRoundedRectangle(backBrush, new Rectangle(Point.Empty, size), new Size(side / cornerScale, side / cornerScale));

        // Half offset is for tile only as it shifts glyph from the center.
        graphics.PixelOffsetMode = PixelOffsetMode.Default;

        DrawGlyph(graphics, glyph, size, MathF.Round(side * glyphScale), color);

        return bitmap;
    }

    private static void DrawGlyph(Graphics graphics, string glyph, Size size, float glyphSize, Color color)
    {
        using var font = new Font(FontFamilyName, glyphSize, FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var format = CreateGlyphFormat();

        // ClearType is not supported for transparent background.
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.DrawString(glyph, font, brush, new RectangleF(PointF.Empty, size), format);
    }

    private static GraphicsPath CreateGlyphPath(string glyph, Size size, float glyphSize)
    {
        // Outline of the small glyph is not precise.
        const int outlineScale = 64;

        using var path = new GraphicsPath();
        // Unlike FontFamily falls back to the default font if there is no such one.
        using var font = new Font(FontFamilyName, glyphSize, FontStyle.Regular, GraphicsUnit.Pixel);
        using var format = CreateGlyphFormat();
        using var matrix = new Matrix();

        path.AddString(glyph, font.FontFamily, (int)FontStyle.Regular, glyphSize * outlineScale, new RectangleF(PointF.Empty, size * outlineScale), format);

        matrix.Scale(1f / outlineScale, 1f / outlineScale);
        path.Transform(matrix);

        return GlyphHinter.Hint(path, glyphSize);
    }

    private static StringFormat CreateGlyphFormat() =>
        // Default LineLimit flag hides glyph if line is higher than image.
        new(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoClip | StringFormatFlags.NoWrap
        };

    public static Icon CreateTaskbarIcon(string glyph)
    {
        var (color, backColor) = TaskbarColors;

        using var bitmap = CreateTileImage(glyph, SystemInformation.SmallIconSize, color, backColor);

        var hIcon = bitmap.GetHicon();
        try
        {
            // Unlike the original icon the cloned one owns its handle.
            using var icon = Icon.FromHandle(hIcon);
            return (Icon)icon.Clone();
        }
        finally
        {
            Win32Utils.DestroyIcon(hIcon);
        }
    }

    private readonly record struct TileColors(Color Color, Color BackColor);

    // Tile contrasts with taskbar, which theme does not depend on the application one.
    private static TileColors TaskbarColors
    {
        get
        {
            if (SystemInformation.HighContrast)
            {
                return new TileColors(SystemColors.Window, SystemColors.WindowText);
            }

            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");

            // Taskbar is always dark if there is no value.
            return key?.GetValue("SystemUsesLightTheme") is int and not 0
                ? new TileColors(Color.White, Color.Black)
                : new TileColors(Color.Black, Color.White);
        }
    }
}