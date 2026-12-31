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
    // All rows are shown without scroll bar.
    private const int GridRows = 25;

    // Client and auto scale widths from the designer. Actual client width might be limited by the screen on start.
    private const float ClientWidthInFontUnits = 720f / 6;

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
        settingsPropertyGrid.DpiLayoutRestored += delegate { FitSize(); };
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

    protected override void OnActivated(EventArgs e)
    {
        this.StopFlashing();
        base.OnActivated(e);

        // Working area might be changed while the window is inactive.
        BeginInvoke(FitSize);
    }

    private bool _isGridLayoutPending;

    // Window restored by another process, e.g. by the taskbar, is in the normal state before its bounds are updated. Minimized window has no client height.
    private bool HasNormalBounds =>
        WindowState == FormWindowState.Normal && ClientSize.Height > 0;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        // Neither grid layout nor window size is updated while the window is minimized. Window might be restored without activation.
        if (!HasNormalBounds)
        {
            _isGridLayoutPending = true;
        }
        else if (_isGridLayoutPending && IsHandleCreated)
        {
            BeginInvoke(FitSize);
        }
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

        _isShown = true;
        _isCenteringPending = StartPosition == FormStartPosition.CenterScreen;
        FitSize();
    }

    private bool _isShown;
    private bool _isCenteringPending;
    private bool _isMoving;

    protected override void OnResizeBegin(EventArgs e)
    {
        _isMoving = true;
        _isCenteringPending = false;
        base.OnResizeBegin(e);
    }

    protected override void OnResizeEnd(EventArgs e)
    {
        base.OnResizeEnd(e);
        _isMoving = false;
        FitSize();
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
            RestoreSizeAndCenter();
        }

        // System disables Restore for the normal window each time system menu is shown.
        if (m.Msg == Win32Utils.Messages.WM_INITMENUPOPUP)
        {
            this.EnableSysRestore();
        }

        // Low-order four bits are used by the system.
        if (m.Msg == Win32Utils.Messages.WM_SYSCOMMAND && (m.WParam.GetInt() & 0xFFF0) == Win32Utils.Consts.SC_RESTORE && HasNormalBounds)
        {
            RestoreSizeAndCenter();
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

    // All grid rows are shown if there is enough room, otherwise grid is reduced to keep the buttons visible.
    private Size GetIntendedSize(Rectangle workingArea)
    {
        if (_isGridLayoutPending)
        {
            _isGridLayoutPending = false;
            settingsPropertyGrid.UpdateLayout();
        }

        var clientWidth = (int)Math.Round(ClientWidthInFontUnits * CurrentAutoScaleDimensions.Width);

        return new Size(
            Math.Min(Width - ClientSize.Width + clientWidth, workingArea.Width),
            Math.Min(settingsPropertyGrid.GetFormHeight(this, GridRows), workingArea.Height));
    }

    // Size depends on DPI and working area of the current display.
    private void FitSize()
    {
        // Size set while the window is being dragged is reset by the system.
        if (!_isShown || _isMoving || !HasNormalBounds)
        {
            return;
        }

        // Window without saved location is centered by the system before its size is adjusted.
        if (_isCenteringPending)
        {
            _isCenteringPending = false;
            RestoreSizeAndCenter();
            return;
        }

        var workingArea = Screen.FromControl(this).WorkingArea;
        var size = GetIntendedSize(workingArea);

        if (size != Size)
        {
            Bounds = new Rectangle(
                new Point(
                    Math.Max(workingArea.Left, Math.Min(Left, workingArea.Right - size.Width)),
                    Math.Max(workingArea.Top, Math.Min(Top, workingArea.Bottom - size.Height))),
                size);
        }
    }

    // CenterToParent uses the screen with the mouse pointer, which might be another one if system menu is used from keyboard.
    private void RestoreSizeAndCenter()
    {
        // Window might be minimized before the asynchronous call below.
        if (!HasNormalBounds)
        {
            _isCenteringPending = true;
            return;
        }

        var workingArea = Screen.FromControl(this).WorkingArea;
        var size = GetIntendedSize(workingArea);
        var dpi = DeviceDpi;

        Bounds = new Rectangle(
            new Point(
                workingArea.X + (workingArea.Width - size.Width) / 2,
                workingArea.Y + (workingArea.Height - size.Height) / 2),
            size);

        // Window across the screens might have had DPI of another one. Grid layout is restored asynchronously.
        if (DeviceDpi != dpi)
        {
            BeginInvoke(RestoreSizeAndCenter);
        }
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
            FitSize();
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
