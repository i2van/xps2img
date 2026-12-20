using System.ComponentModel;

using Xps2Img.Shared.Dialogs;

namespace Xps2Img.Shared.TypeEditors.Dialogs
{
    public abstract class IntEditor : FormEditorBase<IntForm, int?>
    {
        protected override void InitForm(IntForm form, ITypeDescriptorContext context, int? value)
        {
            form.DefaultValue = DefaultValue;
            form.Value = value;
            form.Values = Values;
            form.Objects = Objects;

            form.MinValue = MinValue;
            form.MaxValue = MaxValue;

            form.Title = context?.PropertyDescriptor != null
                            ? context.PropertyDescriptor.DisplayName ?? string.Empty
                            : string.Empty;

            form.TrackBarTickFrequency = TrackBarTickFrequency;
            form.TrackBarLargeChange = TrackBarLargeChange;
        }

        protected abstract int DefaultValue { get; }
        protected abstract int MaxValue { get; }
        protected abstract int MinValue { get; }

        protected abstract int[] Values { get; }

        protected virtual object[] Objects => null;

        protected virtual int TrackBarLargeChange => 1;
        protected virtual int TrackBarTickFrequency => 1;
    }
}
