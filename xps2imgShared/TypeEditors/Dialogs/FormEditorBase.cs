using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Windows.Forms;

using Xps2Img.Shared.Dialogs;

namespace Xps2Img.Shared.TypeEditors.Dialogs
{
    public abstract class FormEditorBase<T, TV> : UITypeEditor where T: Form, IFormValue<TV>, new() where TV: new()
    {
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            var windowsFormsEditorService = provider.GetWindowsFormsEditorService();
            if (windowsFormsEditorService == null)
            {
                return value;
            }

            using (var form = new T())
            {
                InitForm(form, context, (TV)value);

                form.FormClosing += FormClosing;
                windowsFormsEditorService.DropDownControl(form);
                form.FormClosing -= FormClosing;

                return form.DialogResult == DialogResult.OK ? form.Value : value;

                void FormClosing(object sender, FormClosingEventArgs e) =>
                    windowsFormsEditorService.CloseDropDown();
            }
        }

        protected abstract void InitForm(T form, ITypeDescriptorContext context, TV value);

        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) =>
            UITypeEditorEditStyle.DropDown;

        public override bool IsDropDownResizable =>
            true;
    }
}
