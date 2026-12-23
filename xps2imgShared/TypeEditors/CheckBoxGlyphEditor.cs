using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace Xps2Img.Shared.TypeEditors;

// Draws flat check boxes as in Windows Server 2022 regardless of the current Windows theme.
public sealed class CheckBoxGlyphEditor : UITypeEditor
{
    private const float DesignSize      = 13f;
    private const float DesignDpi       = 96f;
    // Aligns check box with text of the other values.
    private const float DesignLeft      = 2f;
    // GDI+ draws pens up to 1.5 px wide as pale hairlines.
    private const float DesignTickWidth = 1.6f;

    private static readonly PointF[] DesignTick = [new(1.95f, 6.15f), new(4.95f, 9.15f), new(11.05f, 3.05f)];

    private static readonly Color BorderColor         = Color.FromArgb(0x33, 0x33, 0x33);
    private static readonly Color DisabledBorderColor = Color.FromArgb(0xCC, 0xCC, 0xCC);

    public override bool GetPaintValueSupported(ITypeDescriptorContext? context) =>
        true;

    public override void PaintValue(PaintValueEventArgs e)
    {
        var bounds = e.Bounds;
        var dpiScale = GetDpi(e) / DesignDpi;
        var size = Math.Min(bounds.Height, (int)Math.Round(DesignSize * dpiScale));
        var location = new Point(bounds.X + (int)Math.Ceiling(DesignLeft * dpiScale), bounds.Y + (bounds.Height - size) / 2);

        DrawCheckBox(e.Graphics, new Rectangle(location, new Size(size, size)), (bool)e.Value!, IsReadOnly(e.Context));

        using (var region = new Region(bounds))
        {
            e.Graphics.ExcludeClip(region);
        }
    }

    // The graphics DPI does not follow the display the grid is on. The editor service is the grid view itself.
    private static float GetDpi(PaintValueEventArgs e) =>
        e.Context?.GetService(typeof(IWindowsFormsEditorService)) is Control control ? control.DeviceDpi : e.Graphics.DpiX;

    private static void DrawCheckBox(Graphics graphics, Rectangle box, bool value, bool disabled)
    {
        var scale = box.Width / DesignSize;
        var borderWidth = Math.Max(1, (int)Math.Round(scale));

        using var foreBrush = new SolidBrush(GetForeColor(disabled));

        graphics.FillRectangle(foreBrush, box);
        graphics.FillRectangle(SystemBrushes.Window, Rectangle.Inflate(box, -borderWidth, -borderWidth));

        if (!value)
        {
            return;
        }

        var smoothingMode = graphics.SmoothingMode;
        var pixelOffsetMode = graphics.PixelOffsetMode;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;

        using (var pen = new Pen(foreBrush, DesignTickWidth * scale))
        {
            graphics.DrawLines(pen, [.. DesignTick.Select(p => new PointF(box.X + p.X * scale, box.Y + p.Y * scale))]);
        }

        graphics.SmoothingMode = smoothingMode;
        graphics.PixelOffsetMode = pixelOffsetMode;
    }

    private static Color GetForeColor(bool disabled) =>
        SystemInformation.HighContrast
            ? disabled ? SystemColors.GrayText : SystemColors.WindowText
            : disabled ? DisabledBorderColor : BorderColor;

    private static bool IsReadOnly(ITypeDescriptorContext? context) =>
        context is { PropertyDescriptor.IsReadOnly: true } ||
        context is { Instance: { } instance } && TypeDescriptor.GetAttributes(instance)[typeof(ReadOnlyAttribute)] is ReadOnlyAttribute { IsReadOnly: true };
}
