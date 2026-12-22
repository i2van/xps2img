using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace Xps2Img.Shared.TypeEditors;

public sealed class CheckBoxGlyphEditor : UITypeEditor
{
    public override bool GetPaintValueSupported(ITypeDescriptorContext? context) =>
        true;

    public override void PaintValue(PaintValueEventArgs e)
    {
        var bounds = e.Bounds;
        var glyphSize = CheckBoxRenderer.GetGlyphSize(e.Graphics, CheckBoxState.UncheckedNormal);
        var location = new Point(bounds.X, bounds.Y + (bounds.Height - glyphSize.Height) / 2);

        CheckBoxRenderer.DrawCheckBox(e.Graphics, location, GetState((bool)e.Value!, IsReadOnly(e.Context)));

        using (var region = new Region(bounds))
        {
            e.Graphics.ExcludeClip(region);
        }
    }

    private static CheckBoxState GetState(bool value, bool disabled) =>
        disabled
            ? value ? CheckBoxState.CheckedDisabled : CheckBoxState.UncheckedDisabled
            : value ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal;

    private static bool IsReadOnly(ITypeDescriptorContext? context) =>
        context is { PropertyDescriptor.IsReadOnly: true } ||
        context is { Instance: { } instance } && TypeDescriptor.GetAttributes(instance)[typeof(ReadOnlyAttribute)] is ReadOnlyAttribute { IsReadOnly: true };
}
