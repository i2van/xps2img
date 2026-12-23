using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Windows.Forms;

using Xps2Img.Shared.Dialogs;

namespace Xps2Img.Shared.TypeEditors.Dialogs;

public abstract class FormEditorBase<T, TV> : UITypeEditor where T: Form, IFormValue<TV>, new() where TV: new()
{
    public override object? EditValue(ITypeDescriptorContext? context, IServiceProvider provider, object? value)
    {
        var windowsFormsEditorService = provider.GetWindowsFormsEditorService();
        if (windowsFormsEditorService is null)
        {
            return value;
        }

        using (var form = new T())
        {
            InitForm(form, context, (TV)value!);

            // Drop-down is sized before the form is scaled by the grid font.
            if (windowsFormsEditorService is Control grid)
            {
                form.Height = (int)Math.Ceiling((double)form.Height * GetTextHeight(grid) / GetTextHeight(form));
            }

            form.FormClosing += FormClosing;
            windowsFormsEditorService.DropDownControl(form);
            form.FormClosing -= FormClosing;

            return form.DialogResult == DialogResult.OK ? form.Value : value;

            void FormClosing(object? sender, FormClosingEventArgs e) =>
                windowsFormsEditorService.CloseDropDown();

            static int GetTextHeight(Control control) =>
                TextRenderer.MeasureText("0", control.Font).Height;
        }
    }

    protected abstract void InitForm(T form, ITypeDescriptorContext? context, TV value);

    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext? context) =>
        UITypeEditorEditStyle.DropDown;

    public override bool IsDropDownResizable =>
        true;
}
