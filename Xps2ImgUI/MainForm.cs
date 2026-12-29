using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

using Microsoft.Win32;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Localization;
using Xps2Img.Shared.Localization.Forms;
using Xps2Img.Shared.Progress;
using Xps2Img.Shared.TypeConverters;
using Xps2Img.Shared.Utils.UI;

using Xps2ImgLib.Utils.Disposables;

using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils;
using Xps2ImgUI.Utils.Interfaces;
using Xps2ImgUI.Utils.UI;
using Xps2ImgUI.Utils.UI.Taskbar;

using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2ImgUI;

public sealed partial class MainForm : Form, IFormLocalization, ISettings
{
    public MainForm()
    {
        InitializeComponent();

        Model = new Xps2ImgModel();

        _updateManager.CheckCompleted += delegate
        {
            this.InvokeIfNeeded(() => RegisterIdleHandler(UpdateCheckCompleted));
        };

        _updateManager.InstallationLaunched += delegate
        {
            this.InvokeIfNeeded(() => RegisterIdleHandler(UpdateInstallationLaunched));
        };

        settingsPropertyGrid.ResetGroupCallback = PropertyGridResetGroupCallback;

        this.EnableFormLocalization();
        settingsPropertyGrid.AdjustHeight(this, 25);
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason != SessionSwitchReason.ConsoleDisconnect &&
            e.Reason != SessionSwitchReason.RemoteDisconnect ||
            !Model.IsRunning)
        {
            return;
        }

        this.InvokeIfNeeded(ShowWarningAndResetCanResume);

        void ShowWarningAndResetCanResume()
        {
            StopConversion();

            // Nobody can close message box in batch mode.
            if (Model.IsBatchMode)
            {
                ShowErrorMessageBox(Resources.Strings.UserSwitchStoppedConversion);
                return;
            }

            ShowMessageBox(Resources.Strings.UserSwitchStoppedConversion, MessageBoxButtons.OK, MessageBoxIcon.Warning);

            Model.CanResume = false;
            UpdateConvertButtons();
        }
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        // Taskbar theme might be changed.
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color)
        {
            this.InvokeIfNeeded(() => UpdateThumbButtons(_isStopButtonShown));
        }
    }

    private bool PropertyGridResetGroupCallback(string label, bool check)
    {
        if (check)
        {
            return settingsPropertyGrid.IsResetByCategoryEnabled(label);
        }

        ResetByCategory(label);

        return true;
    }

    private new void Activate()
    {
        if (Model.IsBatchMode)
        {
            return;
        }

        if (WindowState == FormWindowState.Minimized)
        {
            this.Restore();
        }
        else
        {
            base.Activate();
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        this.RemoveSystemMenuDisabledItems(keepRestore: true);

        _handle = Handle;

        _elapsedTimer.Interval = (int)Estimated.Interval.TotalMilliseconds;
        _elapsedTimer.Tick += delegate { UpdateProgress(true); };

        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        RegisterCultureSpecificConvertButtonSize();

        convertButton.ContextMenuStrip = convertContextMenuStrip;
        convertButton.ToolStripRendererGetter = () => settingsPropertyGrid.ToolStripRenderer;
        convertButton.SplitMenuShowing += delegate { UpdateConvertContextMenu(); };

        var isCommandLineVisible = IsCommandLineVisible;
        IsCommandLineVisible = false;
        IsCommandLineVisible = isCommandLineVisible;

        AdjustPropertyGrid();

        ApplyPreferences();

        FocusFirstRequiredOption(false);

        base.OnLoad(e);

        BeginInvoke((MethodInvoker)InitApplication);

        void InitApplication()
        {
            LocalizationManager.SetUICulture((int)_preferences.ApplicationLanguage);
            CheckForUpdates(true);
        }
    }

    private void RegisterCultureSpecificConvertButtonSize()
    {
        var minimumConvertButtonSize = CultureSpecificConvertButtonSize;
        if (minimumConvertButtonSize.IsEmpty)
        {
            CultureSpecificConvertButtonSize = convertButton.Size;
        }
    }

    // Width of OK and Cancel buttons in dialogs, scaled in the same way as designer values are.
    private int DialogButtonWidth =>
        (int)Math.Round(75 * CurrentAutoScaleDimensions.Width / 6);

    private Size CultureSpecificConvertButtonSize
    {
        get
        {
            _cultureSpecificConvertButtonSize.TryGetValue(LocalizationManager.CurrentUICulture.Name, out var size);
            _cultureSpecificConvertButtonSize.TryGetValue(LocalizationManager.DefaultUICulture.Name, out var defaultSize);

            return size.IsEmpty ? size : new Size(Math.Max(size.Width, defaultSize.Width), Math.Max(size.Height, defaultSize.Height));
        }
        set => _cultureSpecificConvertButtonSize[LocalizationManager.CurrentUICulture.Name] = value;
    }

    public void UICultureChanged()
    {
        convertButton.MinimumSize = Size.Empty;
        convertButton.Text = Resources.Strings.Launch;

        RegisterCultureSpecificConvertButtonSize();

        var convertButtonSize = CultureSpecificConvertButtonSize;
        convertButton.MinimumSize = new Size(Math.Max(convertButtonSize.Width, DialogButtonWidth), convertButtonSize.Height);

        settingsPropertyGrid.RefreshLocalization();

        UpdateElapsedTime();
        UpdateConvertButtons();
    }

    private bool _minimizedChecked;

    protected override void OnActivated(EventArgs e)
    {
        if (WindowState != FormWindowState.Normal && !_minimizedChecked)
        {
            settingsPropertyGrid.UpdateLayout();
            _minimizedChecked = true;
        }
        this.StopFlashing();
        base.OnActivated(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (Model is { IsRunning: true, IsStopPending: false })
        {
            Activate();

            // Nobody can confirm exit in batch mode.
            e.Cancel = Model.IsUserMode && _preferences.ConfirmOnExit && !ShowConfirmationMessageBox(Resources.Strings.ClosingConfirmation);

            if (e.Cancel)
            {
                // Conversion might be completed while confirmation was shown.
                UnregisterIdleHandler(CloseFormHandler);
            }
            else
            {
                EnableConvertControls(ControlState.Default);
                Model.Cancel();
                RegisterIdleHandler(CloseFormHandler, true);
                e.Cancel = true;
            }
        }

        if (!_autoClosed)
        {
            Model.CancelShutdownRequest();
        }

        // Closed without waiting for worker, so its exit code is not known yet.
        if (_isConversionActive && !e.Cancel)
        {
            Model.ExitCode = ReturnCode.UserCancelled;
        }

        // Closed before batch has been launched.
        if (Model.IsBatchMode && !_isBatchLaunched && !e.Cancel)
        {
            Model.CancelPendingLaunch();
            ShowErrorMessageBox(Resources.Strings.ConversionWasAbortedByUser);
        }

        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

        DisposeThumbButtons();

        base.OnFormClosed(e);
    }

    protected override void OnHelpRequested(HelpEventArgs e)
    {
        e.Handled = true;
        ShowHelp();
    }

    protected override void OnShown(EventArgs e)
    {
        if (Model.IsBatchMode)
        {
            RegisterIdleHandler(BatchLaunchIdle);
        }
        base.OnShown(e);
    }

    private const uint WmProgress = Win32Utils.Messages.WM_APP + 1;

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == TaskbarUtils.WM_TaskbarButtonCreated)
        {
            CreateThumbButtons();
        }

        _thumbButtonManager?.DispatchMessage(ref m);

        if (m.Msg == WmProgress)
        {
            // Message should be always read to release its data.
            var conversionProgressEventArgs = m.GetPostMessageData<ConversionProgressEventArgs>();

            // Message might be received after conversion is completed or failed.
            if (_elapsedTimer.Enabled)
            {
                _conversionProgressEventArgs = conversionProgressEventArgs;
                UpdateProgress();
            }
        }

        if (m.Msg == Win32Utils.Messages.WM_NCLBUTTONDBLCLK && m.WParam.GetInt() == Win32Utils.Consts.HTCAPTION)
        {
            CenterToParent();
        }

        // System disables Restore for the normal window each time system menu is shown.
        if (m.Msg == Win32Utils.Messages.WM_INITMENUPOPUP)
        {
            this.EnableSysRestore();
        }

        // Low-order four bits are used by the system.
        if (m.Msg == Win32Utils.Messages.WM_SYSCOMMAND && (m.WParam.GetInt() & 0xFFF0) == Win32Utils.Consts.SC_RESTORE && WindowState == FormWindowState.Normal)
        {
            CenterToCurrentScreen();
            return;
        }

        try
        {
            base.WndProc(ref m);
        }
        catch(NullReferenceException)
        {
            // Weird error under Vista+ when pressing F1 in editors of file open dialog.
        }
    }

    // CenterToParent uses the screen with the mouse pointer, which might be another one if system menu is used from keyboard.
    private void CenterToCurrentScreen()
    {
        var workingArea = Screen.FromControl(this).WorkingArea;

        Location = new Point(
            Math.Max(workingArea.X, workingArea.X + (workingArea.Width - Width) / 2),
            Math.Max(workingArea.Y, workingArea.Y + (workingArea.Height - Height) / 2));
    }

    private bool IsShutdownConfirmed()
    {
        using (new ModalGuard())
        {
            var action = new PostActionTypeConverter().ConvertToString(Model.ShutdownType);

            using (var confirmForm = new CountdownForm(action!, _preferences.WaitForShutdownSeconds)
            {
                OKText = string.Format(Resources.Strings.DoItNowFormat, action),
                ConfirmChecked = !_preferences.ConfirmOnAfterConversion
            })
            {
                // ReSharper disable AccessToDisposedClosure
                using (new EnterLeaveDisposableActions(() => confirmForm.TopMost = true, () => confirmForm.TopMost = false))
                // ReSharper restore AccessToDisposedClosure
                {
                    if (confirmForm.ShowDialog(this) != DialogResult.OK)
                    {
                        Model.CancelShutdownRequest();
                        return false;
                    }

                    _preferences.ConfirmOnAfterConversion = !confirmForm.ConfirmChecked;
                }
            }
        }

        return true;
    }

    private void FlashForm()
    {
        if (Model.IsUserMode && _preferences.FlashWhenCompleted && !this.IsForegroundWindow())
        {
            this.Flash(4);
        }
    }

    internal static string? GetOptionDisplayName(string propertyName) =>
        Xps2Img.Shared.Resources.Strings.ResourceManager.GetString(DefaultLocalizablePropertyDescriptorStrategy.Instance.GetDisplayNameId(typeof(Options), propertyName));

    private bool FocusFirstRequiredOption(bool showMessage = true)
    {
        var firstRequiredPropertyName = Model.FirstRequiredPropertyName;

        if (string.IsNullOrWhiteSpace(firstRequiredPropertyName))
        {
            return false;
        }

        var firstRequiredPropertyDescription = GetOptionDisplayName(firstRequiredPropertyName);

        if (showMessage)
        {
            Activate();

            ShowErrorMessageBox(string.Format(Resources.Strings.SpecifyValueFormat, firstRequiredPropertyDescription), null, false, firstRequiredPropertyDescription, Resources.Strings.ParameterIsRequired, Resources.Strings.EditParameter);

            Model.ExitCode = ReturnCode.NoArgs;

            if (Model.IsBatchMode)
            {
                return true;
            }
        }

        settingsPropertyGrid.SelectGridItem(firstRequiredPropertyName, true, focus: true);

        return true;
    }

    private static string? GetDragFile(IDataObject dataObject)
    {
        if(!dataObject.GetDataPresent(DataFormats.FileDrop))
        {
            return string.Empty;
        }

        var file = dataObject.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files
                     ? files[0]
                     : null;

        return file is not null && (File.GetAttributes(file) & FileAttributes.Directory) == 0
                 ? file
                 : null;
    }

    private string ConvertButtonCleanText =>
        convertButton.Text.Replace("&", string.Empty);

    private static string BrowseImagesButtonText => Resources.Strings.BrowseImages;

    private bool IsCommandLineVisible
    {
        get => !settingsSplitContainer.Panel2Collapsed;
        set
        {
            if (settingsSplitContainer.Panel2Collapsed != value)
            {
                return;
            }

            settingsSplitContainer.Panel2Collapsed = !value;
            if (WindowState == FormWindowState.Normal)
            {
                Height += (commandLineTextBorder.Height + settingsSplitContainer.SplitterWidth)*(value ? 1 : -1);
            }
        }
    }

    private Xps2ImgModel _model = null!;

    [AllowNull]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Xps2ImgModel Model
    {
        get => _model;
        set
        {
            if (value is not null && value != _model)
            {
                SetModel(value);
            }
        }
    }

    private void SetModel(Xps2ImgModel model)
    {
        if (_model is not null)
        {
            _model.OutputDataReceived -= OutputDataReceived;
            _model.ErrorDataReceived -= ErrorDataReceived;
            _model.Completed -= Completed;
            _model.LaunchFailed -= LaunchFailed;
            _model.LaunchSucceeded -= LaunchSucceeded;
            _model.OptionsObjectChanged -= OptionsObjectChanged;

            _model.Dispose();

            // Completed event of the previous model will not be received.
            _isConversionActive = false;

            // Statistics of the previous model.
            UpdateElapsedTime(true);
        }

        _model = model;

        _model.OutputDataReceived += OutputDataReceived;
        _model.ErrorDataReceived += ErrorDataReceived;
        _model.Completed += Completed;
        _model.LaunchFailed += LaunchFailed;
        _model.LaunchSucceeded += LaunchSucceeded;
        _model.OptionsObjectChanged += OptionsObjectChanged;

        _model.Init();
    }

    private readonly IUpdateManager _updateManager = UpdateManager.Create();

    private readonly Dictionary<string, Size> _cultureSpecificConvertButtonSize = new Dictionary<string, Size>();

    private IntPtr _handle;
}
