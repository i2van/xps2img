using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace Xps2Img.Shared.TypeEditors
{
    public class CheckBoxGlyphEditor : UITypeEditor
    {
        public override bool GetPaintValueSupported(ITypeDescriptorContext context) =>
            true;

        public override void PaintValue(PaintValueEventArgs e)
        {
            var bounds = e.Bounds;
            var glyphSize = CheckBoxRenderer.GetGlyphSize(e.Graphics, CheckBoxState.UncheckedNormal);
            var location = new Point(bounds.X, bounds.Y + (bounds.Height - glyphSize.Height) / 2);

            CheckBoxRenderer.DrawCheckBox(e.Graphics, location, GetState((bool)e.Value, IsReadOnly(e.Context)));

            using (var region = new Region(bounds))
            {
                e.Graphics.ExcludeClip(region);
            }
        }

        private static CheckBoxState GetState(bool value, bool disabled) =>
            disabled
                ? value ? CheckBoxState.CheckedDisabled : CheckBoxState.UncheckedDisabled
                : value ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal;

        private static bool IsReadOnly(ITypeDescriptorContext context) =>
            context?.PropertyDescriptor?.IsReadOnly == true ||
            context?.Instance != null && TypeDescriptor.GetAttributes(context.Instance)[typeof(ReadOnlyAttribute)] is ReadOnlyAttribute { IsReadOnly: true };
    }
}

