using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

using Xps2Img.Shared.Utils;
using Xps2Img.Shared.Utils.UI;

using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI;

public partial class MainForm
{
    private void ShowErrorMessageBox(string text, string? details = null, bool error = true, string? taskInstruction = null, string? taskText = null, string? closeText = null)
    {
        var message = text.AppendDot();

        if (Model.IsBatchMode)
        {
            WriteToParentConsole(message);
            return;
        }

        if (Model.ShutdownRequested)
        {
            return;
        }

        var dialogResult = TaskDialogUtils.Show(
                                Handle,
                                Resources.Strings.WindowTitle,
                                taskInstruction,
                                taskText.AppendDot(),
                                error ? TaskDialogIcon.Error : TaskDialogIcon.Warning,
                                t => AddDetails(t, details),
                                new TaskDialogCommandInfo(DialogResult.Cancel, closeText));

        if(dialogResult == TaskDialogUtils.NotSupported)
        {
            ShowMessageBox(message, MessageBoxButtons.OK, error ? MessageBoxIcon.Error : MessageBoxIcon.Warning);
        }
    }

    internal static void WriteToParentConsole(string message)
    {
        // Output might be redirected even if parent process has no console. Nothing is written if there is no output at all.
        var isConsoleAttached = Win32Utils.AttachConsole();

        try
        {
            // Console.Out keeps handle of the console attached first, which is not valid after console has been freed.
            using (var output = Console.OpenStandardOutput())
            {
                // Without console output encoding is ANSI one, which might have no characters of the message.
                var encoding = isConsoleAttached ? Console.OutputEncoding : Encoding.UTF8;
                output.Write(encoding.GetBytes(message + Environment.NewLine));
            }
        }
        catch (IOException)
        {
            // Exit code should not depend on whether message has been written.
        }
        finally
        {
            if (isConsoleAttached)
            {
                Win32Utils.FreeConsole();
            }
        }
    }

    private DialogResult ShowMessageBox(string text, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton messageBoxDefaultButton = MessageBoxDefaultButton.Button1)
    {
        if (IsDisposed)
        {
            return DialogResult.Cancel;
        }

        using (new ModalGuard())
        {
            return MessageBox.Show(this, text, Resources.Strings.WindowTitle, buttons, icon, messageBoxDefaultButton);
        }
    }

    private bool ShowConfirmationMessageBox(string text, string? messageToAppend = null, MessageBoxDefaultButton messageBoxDefaultButton = MessageBoxDefaultButton.Button2, MessageBoxIcon messageBoxIcon = MessageBoxIcon.Exclamation, Exception? exception = null)
    {
        GetTaskDialogMessageParams(
            text,
            out var taskInstruction,
            out var taskText,
            out var taskDialogStandardIcon,
            out var footerCheckBoxChecked,
            out var noConfirmation,
            out var footerLinkText,
            out var footerLinkClicked,
            out var hideDetails,
            out var showDetails,
            out var okCommand);

        if (!string.IsNullOrWhiteSpace(messageToAppend))
        {
            text += messageToAppend;
        }

        #if DEBUG
        if (string.IsNullOrWhiteSpace(taskText))
        {
            throw new InvalidOperationException("Unknown confirmation: " + text);
        }
        #endif

        var dialogResult = string.IsNullOrWhiteSpace(taskText)
                            ? TaskDialogUtils.NotSupported
                            : TaskDialogUtils.Show(
                                Handle,
                                Resources.Strings.WindowTitle,
                                taskInstruction,
                                taskText,
                                taskDialogStandardIcon,
                                noConfirmation is null ? null : Resources.Strings.AlwaysConfirmAndDoNotAskAgain,
                                out footerCheckBoxChecked,
                                InitializeTaskDialog,
                                new TaskDialogCommandInfo(DialogResult.OK,          okCommand),
                                new TaskDialogCommandInfo(DialogResult.Cancel,      Resources.Strings.NoBackToApplication));

        if (!text.EndsWith("\n"))
        {
            text += StringUtils.SpaceString;
        }

        var result = DialogResult.OK == (
            dialogResult != TaskDialogUtils.NotSupported
                ? dialogResult
                : ShowMessageBox(text + Resources.Strings.PressToProceedMessage, MessageBoxButtons.OKCancel, messageBoxIcon, messageBoxDefaultButton)
        );

        if (result && footerCheckBoxChecked)
        {
            noConfirmation?.Invoke();
        }

        return result;

        void InitializeTaskDialog(TaskDialogPage taskDialog)
        {
            TaskDialogUtils.AddDetails(taskDialog, messageToAppend, hideDetails, showDetails);
            AddExceptionDetails(taskDialog, exception);

            if (footerLinkText is not null && footerLinkClicked is not null)
            {
                TaskDialogUtils.AddFooterLink(taskDialog, footerLinkText, footerLinkClicked);
            }
        }
    }

    private void GetTaskDialogMessageParams(
        string message,
        out string? taskInstruction,
        out string? taskText,
        out TaskDialogIcon taskDialogStandardIcon,
        out bool footerCheckBoxChecked,
        out Action? noConfirmation,
        out string? footerLinkText,
        out Action? footerLinkClicked,
        out string hideDetails,
        out string showDetails,
        out string? okCommand)
    {
        footerLinkText = null;
        footerLinkClicked = null;

        hideDetails = Resources.Strings.HideDetails;
        showDetails = Resources.Strings.ShowDetails;

        taskDialogStandardIcon = TaskDialogIcon.Warning;

        noConfirmation = null;

        footerCheckBoxChecked = false;

        taskText = null;
        taskInstruction = null;
        okCommand = null;

        if (message == Resources.Strings.DeleteConvertedImagesConfirmation)
        {
            taskInstruction = Resources.Strings.DeleteImagesConfirmation;
            taskText = Resources.Strings.WouldYouLikeToDeleteImages;
            okCommand = Resources.Strings.YesDeleteImages;
            noConfirmation = () => _preferences.ConfirmOnDelete = false;
        }
        else if (message == Resources.Strings.ConversionStopConfirmation)
        {
            taskInstruction = Resources.Strings.StopConversionConfirmation;
            taskText = Resources.Strings.WouldYouLikeToStopConversion;
            okCommand = Resources.Strings.YesStopConversion;
            noConfirmation = () => _preferences.ConfirmOnStop = false;
        }
        else if (message == Resources.Strings.ClosingConfirmation)
        {
            taskInstruction = Resources.Strings.CloseApplicationConfirmation;
            taskText = Resources.Strings.WouldYouLikeToAbortConversionAndCloseApplication;
            okCommand = Resources.Strings.YesAbortAndClose;
            noConfirmation = () => _preferences.ConfirmOnExit = false;
        }
        else if (message == Resources.Strings.UpdatesCheckFailedWarning)
        {
            taskInstruction = Resources.Strings.UpdatesCheckFailed;
            taskText = Resources.Strings.WouldYouLikeToCheckForUpdatesManually;
            okCommand = Resources.Strings.YesCheckForUpdatesManually;
        }
        else if (message == Resources.Strings.DownloadFailedWarning)
        {
            taskInstruction = Resources.Strings.DownloadFailed;
            taskText = Resources.Strings.WouldYouLikeToDownloadUpdateManually;
            okCommand = Resources.Strings.YesDownloadManually;
        }
        else if (message == Resources.Strings.UpdateFailedWarning)
        {
            taskInstruction = Resources.Strings.UpdateFailed;
            taskText = Resources.Strings.WouldYouLikeToDownloadAndUpdateManually;
            okCommand = Resources.Strings.YesDownloadAndUpdateManually;
        }
        else if (message == Resources.Strings.NewUpdateIsAvailable)
        {
            taskInstruction = Resources.Strings.NewUpdateAvailable;
            taskText = Resources.Strings.WouldYouLikeToDownloadItAndUpdateApplication;
            footerLinkText = Resources.Strings.VisitDownloadPage;
            footerLinkClicked = OpenDownloadPage;
            hideDetails = Resources.Strings.HideReleaseDetails;
            showDetails = Resources.Strings.ShowReleaseDetails;
            okCommand = Resources.Strings.YesDownloadAndUpdate;
            taskDialogStandardIcon = TaskDialogIcon.Information;
        }
        else if (message == Resources.Strings.ConversionCompletedWithErrors)
        {
            taskInstruction = Resources.Strings.CompletedWithErrors;
            taskText = Resources.Strings.WouldYouLikeToCopyPageNumbersToClipboard;
            okCommand = Resources.Strings.YesCopyToClipboard;
        }
    }

    private static void AddDetails(TaskDialogPage taskDialog, string? message) =>
        TaskDialogUtils.AddDetails(taskDialog, message, Resources.Strings.HideDetails, Resources.Strings.ShowDetails);

    internal static void AddExceptionDetails(TaskDialogPage taskDialog, Exception? ex) =>
        TaskDialogUtils.AddExceptionDetails(taskDialog, ex, Resources.Strings.HideDetails, Resources.Strings.ShowDetails);
}
