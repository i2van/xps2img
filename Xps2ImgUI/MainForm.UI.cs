using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;

using Xps2Img.Shared.Progress;

using Timer = System.Windows.Forms.Timer;

using Xps2Img.Shared.Utils;

using Xps2ImgUI.Attributes.OptionsHolder;
using Xps2ImgUI.Model;
using Xps2ImgUI.Utils.UI;
using Xps2ImgUI.Utils.UI.Taskbar;

namespace Xps2ImgUI;

public partial class MainForm
{
    private void UpdateProgress(bool fromTimer = false)
    {
        if (_conversionProgressEventArgs is null)
        {
            return;
        }

        var percent = _conversionProgressEventArgs.Percent;
        var pages   = _conversionProgressEventArgs.Pages;
        var file    = _conversionProgressEventArgs.File;

        _estimated.Calculate(percent, fromTimer);

        var intPercent = (int) percent;

        Text = string.Format(Resources.Strings.WindowTitleProgressFormat, Resources.Strings.WindowTitle, intPercent, pages, Path.GetFileName(file), _estimated.Left, _estimated.Elapsed, _srcFileDisplayName);
        progressBar.Value = intPercent;

        this.SetProgressValue(progressBar.Value, progressBar.Maximum);
    }

    private void UpdateConvertButtons(bool? isRunning = null)
    {
        var isRunningBool = isRunning ?? Model.IsRunning;

        convertButton.Text = isRunningBool
                                ? Resources.Strings.Stop
                                : Model.CanResume && (_activeAlwaysResume ?? _preferences.AlwaysResume)
                                    ? Resources.Strings.Resume
                                    : Resources.Strings.Launch;

        convertButton.ContextMenuStrip = isRunningBool ? null : convertContextMenuStrip;

        _isStopButtonShown = isRunningBool;

        UpdateThumbButtons(isRunningBool);
    }

    // Called again when Explorer is restarted, so buttons should reflect the current state.
    private void CreateThumbButtons()
    {
        DisposeThumbButtons();

        _thumbButtonManager = new ThumbButtonManager(Handle);

        _thumbButton = _thumbButtonManager.CreateThumbButton(Glyphs.CreateTaskbarIcon(_isStopButtonShown ? Glyphs.Stop : Glyphs.Play), ConvertButtonCleanText, delegate { ExecuteConversion(ExecuteFlags.Convert | ExecuteFlags.ActivateWindow); });
        _thumbButton.DismissOnClick = true;

        _thumbButtonBrowse = _thumbButtonManager.CreateThumbButton(Glyphs.CreateTaskbarIcon(Glyphs.BrowseImages), BrowseImagesButtonText, BrowseConvertedImagesToolStripButtonClick);
        _thumbButtonBrowse.DismissOnClick = true;

        _thumbButtonManager.AddThumbButtons(_thumbButton, _thumbButtonBrowse);

        // Updates taskbar, so buttons should be added already.
        _thumbButton.Enabled = convertButton.Enabled;
    }

    private void DisposeThumbButtons()
    {
        _thumbButton?.Icon.Dispose();
        _thumbButtonBrowse?.Icon.Dispose();

        _thumbButton = _thumbButtonBrowse = null;
        _thumbButtonManager = null;
    }

    private void UpdateThumbButtons(bool isRunning)
    {
        if (_thumbButtonManager is null)
        {
            return;
        }

        Icon?[] oldIcons = [_thumbButton?.Icon, _thumbButtonBrowse?.Icon];

        if (_thumbButton is not null)
        {
            _thumbButton.Tooltip = ConvertButtonCleanText;
            _thumbButton.Icon = Glyphs.CreateTaskbarIcon(isRunning ? Glyphs.Stop : Glyphs.Play);
        }

        if (_thumbButtonBrowse is not null)
        {
            _thumbButtonBrowse.Tooltip = BrowseImagesButtonText;
            _thumbButtonBrowse.Icon = Glyphs.CreateTaskbarIcon(Glyphs.BrowseImages);
        }

        _thumbButtonManager.RefreshThumbButtons();

        foreach (var oldIcon in oldIcons)
        {
            oldIcon?.Dispose();
        }
    }

    private void UpdateRunningStatus(bool isRunning)
    {
        if (!isRunning)
        {
            _elapsedTimer.Stop();

            UpdateElapsedTime();
        }

        UpdateConvertButtons(isRunning);

        UpdateSettingsControls();

        progressBar.Value = 0;

        // Worker might be finished already, so do not rely on Model.IsRunning.
        if (isRunning)
        {
            return;
        }

        this.SetProgressState(TaskbarProgressState.NoProgress);

        // Shutdown is never requested on delete, but batch should exit anyway.
        if (Model.ShutdownRequested || Model.IsBatchMode)
        {
            RegisterIdleHandler(CloseFormHandler, true);
            if (Model.IsBatchMode)
            {
                base.Activate();
            }
        }
    }

    // Failed conversion might be still stopping, so model should not be changed or replaced until it is completed.
    private void UpdateSettingsControls()
    {
        settingsPropertyGrid.ReadOnly = _isConversionActive;

        _shortenExtensionToolStripMenuItem.Enabled =
            _resetToolStripButton!.Enabled =
                _loadToolStripButton.Enabled = !_isConversionActive;
    }

    private void UpdateElapsedTime(bool reset = false)
    {
        Text = Resources.Strings.WindowTitle;

        if (reset)
        {
            _estimated.Reset();
            return;
        }

        if (!_preferences.ShowElapsedTimeAndStatistics || _estimated.IsNone)
        {
            return;
        }

        Text += _estimated.FormatRatio(
                    Model.PagesProcessedTotal,
                    Model.PagesTotal,
                    Model.IsDeleteMode,
                    Resources.Strings.ElapsedTimeTextTemplate,
                    Resources.Strings.ElapsedTimeTextTemplateShort);
    }
    
    private void UpdateFailedStatus(string message, string? details = null, int? page = null)
    {
        _conversionFailed = true;

        // Conversion continues if error is ignored, so its status is updated on completion.
        var isRunning = Model.IsRunning;

        if (!isRunning)
        {
            this.SetProgressState(TaskbarProgressState.Error);
        }

        FlashForm();

        if (page.HasValue)
        {
            message = string.Format(CultureInfo.InvariantCulture, Resources.Strings.UpdatePageFailedStatus, page, message);
        }

        if (!isRunning)
        {
            UpdateRunningStatus(false);
        }

        _isErrorMessageShown = true;

        ShowErrorMessageBox(message, details, true, Resources.Strings.ConversionFailed, message, Resources.Strings.BackToApplication);

        _isErrorMessageShown = false;

        // Conversion with ignored errors has been completed while message was shown.
        if (IsCompletedWithIgnoredErrors)
        {
            HandleErrorPages();
        }
    }

    private void UpdateCommandLine(bool canResume = false)
    {
        Model.CanResume = Model.CanResume && canResume;

        commandLineTextBox.Text = FormatCommandLine(false);
        _uiCommandLine = FormatCommandLine(true);

        // Stop button is shown until conversion is completed.
        if (!_isConversionActive)
        {
            UpdateConvertButtons();
        }
    }

    private string GetShowCommandLineToolTipText() =>
        IsCommandLineVisible
            ? Resources.Strings.HideCommandLine
            : Resources.Strings.ShowCommandLine;

    private void UpdateShowCommandLineCommand()
    {
        settingsPropertyGrid.SetGlyph(_showCommandLineToolStripButton, IsCommandLineVisible ? Glyphs.HideCommandLine : Glyphs.ShowCommandLine);
        _showCommandLineToolStripButton.ToolTipText = GetShowCommandLineToolTipText();

        settingsPropertyGrid.UpdateToolStripToolTip();
    }

    private string FormatCommandLine(bool isUi)
    {
        _srcFileDisplayName = Path.GetFileNameWithoutExtension(Model.SrcFile);
        var commandLine = Model.FormatCommandLine(isUi ? _model.OptionsObject.ExcludedOnSave : _model.OptionsObject.ExcludedOnView);
        var separator = string.IsNullOrEmpty(commandLine) ? string.Empty : StringUtils.SpaceString;

        var exe = isUi ? Program.Xps2ImgUIExecutable : Program.Xps2ImgExecutable;
        if (!(_useFullExePath ?? _preferences.UseFullExePath))
        {
            exe = Path.GetFileName(exe) ?? exe;
        }

        return string.Format((exe.Any(char.IsWhiteSpace) || OptionsFormatter.ShouldQuote(exe) ? "\"{0}\"" : "{0}") + "{1}{2}", exe, separator, commandLine);
    }

    private void EnableConvertControls(ControlState controlState = ControlState.EnabledAndFocused)
    {
        var enabled = (controlState & ControlState.Enabled) != 0;
        var focused = (controlState & ControlState.Focused) != 0;

        if (_thumbButton is not null)
        {
            _thumbButton.Enabled = enabled;
        }

        convertButton.Enabled = enabled;

        if (enabled && focused)
        {
            convertButton.Focus();
        }
    }

    private string ConvertedImagesFolder =>
        Xps2ImgLib.Converter.GetOutputDirFor(Model.SrcFile, Model.OutDir, true);

    private volatile ConversionProgressEventArgs? _conversionProgressEventArgs;

    private bool _conversionFailed;
    private bool _isErrorMessageShown;

    // Unlike Model.IsRunning it is reset after worker has finished and exit code is known. UI thread only.
    private bool _isConversionActive;

    private bool _isStopButtonShown;

    private string? _srcFileDisplayName;
    private string _uiCommandLine = null!;

    private readonly Timer _elapsedTimer = new Timer();

    private readonly Estimated _estimated = new Estimated();
}
