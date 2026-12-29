using System;
using System.Windows.Forms;

using Xps2Img.Shared.Utils.UI;

using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;
using Xps2ImgUI.Utils.UI.Taskbar;

namespace Xps2ImgUI;

public partial class MainForm
{
    [Flags]
    private enum ExecuteFlags
    {
        Resume          = 0b_0001,
        Convert         = 0b_0010,
        ActivateWindow  = 0b_0100,
        NoResume        = 0b_1000
    }

    [Flags]
    private enum ControlState
    {
        Default = 0,
        Enabled = 0b_01,
        Focused = 0b_10,
        EnabledAndFocused = Enabled | Focused
    }

    private void ConvertButtonClick(object? sender, EventArgs e) =>
        ExecuteConversion(ExecuteFlags.Convert | (sender is Button ? 0 : ExecuteFlags.NoResume));

    private void ResumeToolStripMenuItemClick(object? sender, EventArgs e) =>
        ExecuteConversion(ExecuteFlags.Resume);

    // Stop button might be still enabled.
    private bool IsConversionStopping =>
        _isConversionActive && !Model.IsRunning;

    private void ExecuteConversion(ExecuteFlags executeFlags)
    {
        if (IsConversionStopping)
        {
            return;
        }

        if (!Model.IsRunning && !settingsPropertyGrid.Validate())
        {
            return;
        }

        var canResume = (executeFlags & ExecuteFlags.NoResume) == 0 && Model.CanResume;
        var execute = (executeFlags & ExecuteFlags.Convert) != 0 && !(canResume && _preferences.AlwaysResume);

        var conversionType = execute ? ConversionType.Convert : ConversionType.Resume;

        if (execute && canResume && _preferences is { SuggestResume: true, AlwaysResume: false } && !Model.IsRunning)
        {
            if ((executeFlags & ExecuteFlags.ActivateWindow) != 0)
            {
                Activate();
            }

            if (ModalGuard.IsEntered)
            {
                return;
            }

            if (!ConfirmResume(ref conversionType))
            {
                return;
            }
        }

        ExecuteConversion(conversionType);
    }

    private bool ConfirmResume(ref ConversionType conversionType)
    {
        if (!ShowConfirmResumeDialog(out var footerCheckBoxChecked, out var dialogResult))
        {
            return false;
        }

        _preferences.SuggestResume = !footerCheckBoxChecked;

        if (dialogResult != DialogResult.Yes)
        {
            return true;
        }

        conversionType = ConversionType.Resume;
        _preferences.AlwaysResume = footerCheckBoxChecked;

        return true;
    }

    private bool ShowConfirmResumeDialog(out bool footerCheckBoxChecked, out DialogResult dialogResult)
    {
        dialogResult = TaskDialogUtils.Show(
            Handle,
            Resources.Strings.WindowTitle,
            Resources.Strings.ResumeConversionConfirmation,
            Resources.Strings.ResumeLastConversionSuggestion,
            TaskDialogIcon.Warning,
            Resources.Strings.RememberChoiceAndDoNotAskAgain,
            out footerCheckBoxChecked,
            null,
            new TaskDialogCommandInfo(DialogResult.Yes, Resources.Strings.YesResumeConversion),
            new TaskDialogCommandInfo(DialogResult.No, Resources.Strings.NoStartConversionOver),
            new TaskDialogCommandInfo(DialogResult.Cancel, Resources.Strings.BackToApplication));

        if (dialogResult == TaskDialogUtils.NotSupported)
        {
            dialogResult = ShowMessageBox(Resources.Strings.ResumeLastConversionSuggestion, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        }

        return dialogResult != DialogResult.Cancel;
    }

    private void StopConversion()
    {
        if (Model.IsRunning)
        {
            EnableConvertControls(ControlState.Default);
            Model.Cancel();
        }
    }

    private void ExecuteConversion(ConversionType conversionType)
    {
        if (Model.IsRunning)
        {
            if (Model.IsUserMode && _preferences.ConfirmOnStop && !ShowConfirmationMessageBox(Resources.Strings.ConversionStopConfirmation) || !Model.IsRunning)
            {
                return;
            }

            StopConversion();
            return;
        }

        if (IsConversionStopping)
        {
            return;
        }

        EnableConvertControls(ControlState.Default);

        if (ModalGuard.IsEntered)
        {
            Activate();
            EnableConvertControls();

            return;
        }

        _conversionFailed = false;

        if (FocusFirstRequiredOption())
        {
            EnableConvertControls(ControlState.Enabled);
            return;
        }

        Text = string.Format(Resources.Strings.WindowTitleLaunchingFormat, Resources.Strings.WindowTitle);

        this.SetProgressState(TaskbarProgressState.Indeterminate);

        if (conversionType != ConversionType.Resume)
        {
            _estimated.Reset();
            _conversionProgressEventArgs = null;
        }

        _elapsedTimer.Start();

        Model.Launch(conversionType);

        _isConversionActive = true;

        UpdateRunningStatus(true);
    }

    private void ExecuteDeleteImages()
    {
        if (Model.IsBatchMode || !_preferences.ConfirmOnDelete || ShowConfirmationMessageBox(Resources.Strings.DeleteConvertedImagesConfirmation))
        {
            ExecuteConversion(ConversionType.Delete);
        }
    }

    private void ShowHelp()
    {
        if (ModalGuard.IsEntered)
        {
            return;
        }

        if (!HelpUtils.ShowPropertyHelp(settingsPropertyGrid, HelpUtils.HelpTopicOptions))
        {
            HelpUtils.ShowHelpTableOfContents();
        }
    }

    private void ResetAll()
    {
        UpdateElapsedTime(true);

        Model.Reset();
    }

    private void ResetByCategory(string category, bool isLabel = true)
    {
        var srcFile = Model.SrcFile;

        settingsPropertyGrid.ResetByCategory(category, isLabel);

        if (!IsSameSrcFile(srcFile, Model.SrcFile))
        {
            SrcFileChanged();
            settingsPropertyGrid.Refresh();
        }

        Model.FireOptionsObjectChanged();

        UpdateCategoryReset();
    }

    private void ApplyPreferences(bool byUser = false)
    {
        ApplyClassicLook(_preferences);

        settingsPropertyGrid.AllowAutoComplete = _preferences.AutoCompleteFilenames;

        convertContextMenuStrip.RenderMode = settingsPropertyGrid.ContextMenuStripRenderMode;

        var canResume = Model.ShortenExtension == _preferences.ShortenExtension;

        if (byUser)
        {
            Model.ShortenExtension = _preferences.ShortenExtension;
        }
        else
        {
            SyncShortenExtension();
        }

        UpdateCommandLine(byUser && canResume);
    }

    private void ApplyClassicLook(Preferences preferences)
    {
        settingsPropertyGrid.ModernLook = !preferences.ClassicLook;

        // Its vertical bar is drawn by the property grid toolbar renderer.
        convertButton.Invalidate();
    }

    // Option is turned on if either command line (settings file) or preferences have it. Batch uses command line only.
    private void SyncShortenExtension()
    {
        if (Model.IsUserMode)
        {
            Model.ShortenExtension |= _preferences.ShortenExtension;
        }

        _preferences.ShortenExtension = Model.ShortenExtension;
    }
}
