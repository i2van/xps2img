using System;
using System.Windows.Forms;

using Xps2Img.Shared.Utils.UI;

namespace Xps2ImgUI.Utils.UI;

internal readonly record struct TaskDialogCommandInfo(DialogResult DialogResult, string? Text, string? Instruction = null);

internal static class TaskDialogUtils
{
    public const DialogResult NotSupported = DialogResult.None;

    public static DialogResult Show(IntPtr ownerWindowHandle, string caption, string? instructionText, string? text, TaskDialogIcon icon, Action<TaskDialogPage>? beforeShow, params TaskDialogCommandInfo[] taskDialogCommandInfos) =>
        Show(ownerWindowHandle, caption, instructionText, text, icon, null, out _, beforeShow, taskDialogCommandInfos);

    public static DialogResult Show(IntPtr ownerWindowHandle, string caption, string? instructionText, string? text, TaskDialogIcon icon, string? footerCheckBoxText, out bool footerCheckBoxChecked, Action<TaskDialogPage>? beforeShow, params TaskDialogCommandInfo[] taskDialogCommandInfos)
    {
        using (new ModalGuard())
        {
            var page = new TaskDialogPage
            {
                Caption = caption,
                Heading = instructionText,
                Text = text,
                Icon = icon,
                AllowCancel = true,
                Verification = footerCheckBoxText is null ? null : new TaskDialogVerificationCheckBox(footerCheckBoxText, false)
            };

            foreach (var taskDialogCommandInfo in taskDialogCommandInfos)
            {
                page.Buttons.Add(new TaskDialogCommandLinkButton(taskDialogCommandInfo.Text, taskDialogCommandInfo.Instruction)
                {
                    Tag = taskDialogCommandInfo.DialogResult
                });
            }

            beforeShow?.Invoke(page);

            var taskDialogButton = TaskDialog.ShowDialog(ownerWindowHandle, page, TaskDialogStartupLocation.CenterOwner);

            footerCheckBoxChecked = page.Verification?.Checked ?? false;

            return taskDialogButton?.Tag is DialogResult dialogResult ? dialogResult : DialogResult.Cancel;
        }
    }

    public static void AddFooterText(TaskDialogPage page, string? footerText)
    {
        if (string.IsNullOrWhiteSpace(footerText))
        {
            return;
        }

        page.EnableLinks = true;
        page.Footnote = new TaskDialogFootnote(footerText);
        page.LinkClicked += TaskDialogLinkClicked;
    }

    // Dialog text might have links as well, so the action does not depend on the link clicked.
    public static void AddFooterLink(TaskDialogPage page, string text, Action linkClicked)
    {
        page.EnableLinks = true;
        page.Footnote = new TaskDialogFootnote($"<a href=\"#\">{text}</a>");
        page.LinkClicked += delegate { linkClicked(); };
    }

    public static void AddDetails(TaskDialogPage page, string? message, string showLess, string showMore)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        page.Expander = new TaskDialogExpander(message.Trim())
        {
            CollapsedButtonText = showMore,
            ExpandedButtonText = showLess,
            Position = TaskDialogExpanderPosition.AfterFootnote
        };
    }

    public static void AddExceptionDetails(TaskDialogPage page, Exception? ex, string showLess, string showMore)
    {
        if (ex is null)
        {
            return;
        }

        AddDetails(page, ex.ToString(), showLess, showMore);
    }

    private static void TaskDialogLinkClicked(object? sender, TaskDialogLinkClickedEventArgs args) =>
        Explorer.ShellExecute(args.LinkHref);
}
