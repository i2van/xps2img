using System;
using System.Collections;
using System.Windows.Forms;
using System.Windows.Forms.Design;

using Xps2Img.Shared.Utils;
using Xps2Img.Shared.Utils.UI;

using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Controls.PropertyGridEx;

// http://social.msdn.microsoft.com/Forums/da-DK/winforms/thread/fa180d07-9c1f-4125-981b-b4ea783cd451
// ReSharper disable once InconsistentNaming
internal sealed class PropertyGridExUIService : IUIService
{
    private readonly PropertyGridEx _propertyGrid;

    public PropertyGridExUIService(PropertyGridEx grid) =>
        _propertyGrid = grid;

    public DialogResult ShowDialog(Form form)
    {
        using (new ModalGuard())
        {
            var propertyDescriptor = _propertyGrid.SelectedGridItem!.PropertyDescriptor;

            // Editors show their own dialogs using this service as well.
            var detailsTextBox = form.GetType().Name == "GridErrorDialog" ? WinFormsAccessors.DetailsTextBox(form) : null;
            var displayName = propertyDescriptor?.DisplayName;

            var title = string.Format(Resources.Strings.ValidationErrorFormat, displayName);
            var message = detailsTextBox?.Text.AppendDot();

            var dialogResult = TaskDialogUtils.Show(
                                _propertyGrid.Handle,
                                title,
                                displayName,
                                message,
                                TaskDialogIcon.Error,
                                AddHelpLink,
                                new TaskDialogCommandInfo(DialogResult.OK, Resources.Strings.ValueEdit),
                                new TaskDialogCommandInfo(DialogResult.Cancel, Resources.Strings.ValueRevert));

            if (dialogResult == TaskDialogUtils.NotSupported)
            {
                dialogResult = MessageBox.Show(_propertyGrid,
                                $@"{message}{Resources.Strings.CancelToUsePreviousValidValue.Replace("\n", Environment.NewLine)}",
                                title,
                                MessageBoxButtons.OKCancel,
                                MessageBoxIcon.Error);
            }

            _propertyGrid.HasErrors = dialogResult == DialogResult.OK;

            return dialogResult;

            void AddHelpLink(TaskDialogPage taskDialog)
            {
                if (HelpUtils.GetPropertyTopic(propertyDescriptor?.Name) is { } topic)
                {
                    TaskDialogUtils.AddFooterLink(taskDialog, Resources.Strings.OpenHelp, () => HelpUtils.ShowHelpTopic(topic));
                }
            }
        }
    }

    public bool CanShowComponentEditor(object component) => throw new NotSupportedException();
    public IWin32Window GetDialogOwnerWindow() => throw new NotSupportedException();
    public void SetUIDirty() => throw new NotSupportedException();
    public bool ShowComponentEditor(object component, IWin32Window parent) => throw new NotSupportedException();
    public void ShowError(Exception ex, string message) => throw new NotSupportedException();
    public void ShowError(Exception ex) => throw new NotSupportedException();
    public void ShowError(string message) => throw new NotSupportedException();
    public DialogResult ShowMessage(string message, string caption, MessageBoxButtons buttons) => throw new NotSupportedException();
    public void ShowMessage(string message, string caption) => throw new NotSupportedException();
    public void ShowMessage(string message) => throw new NotSupportedException();
    public bool ShowToolWindow(Guid toolWindow) => throw new NotSupportedException();
    public IDictionary Styles => throw new NotSupportedException();
}
