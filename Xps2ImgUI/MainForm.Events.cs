using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.ComponentModel;
using System.Threading;
using System.Windows.Forms;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Utils;
using Xps2Img.Shared.Utils.UI;

using Xps2ImgLib.Utils.Disposables;

using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;

using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2ImgUI;

public partial class MainForm
{
    private void OptionsObjectChanged(object? sender, EventArgs e)
    {
        // Model might be replaced several times on start, so the last one is synchronized on load.
        if (IsHandleCreated)
        {
            SyncShortenExtension();
        }

        settingsPropertyGrid.SelectedObject = Model.OptionsObject;
        Refresh();

        UpdateCommandLine();
    }

    private void BatchLaunchIdle(object? sender, EventArgs eventArgs)
    {
        UnregisterIdleHandler(BatchLaunchIdle);

        _isBatchLaunched = true;

        if (Model.Clean)
        {
            ExecuteDeleteImages();
        }
        else
        {
            ExecuteConversion(ConversionType.Convert);
        }
    }

    private bool CanDropFile =>
        !_isConversionActive && !Model.IsRunning && !ModalGuard.IsEntered;

    private void MainFormDragEnter(object? sender, DragEventArgs e) =>
        e.Effect = !CanDropFile || string.IsNullOrWhiteSpace(GetDragFile(e.Data!))
                     ? DragDropEffects.None
                     : DragDropEffects.Copy;

    private void MainFormDragDrop(object? sender, DragEventArgs e)
    {
        // Conversion might be started while dragging.
        if (!CanDropFile)
        {
            return;
        }

        var file = GetDragFile(e.Data!);

        if (SettingsManager.IsSettingFile(file))
        {
            // Exception thrown while dropping might not be reported.
            BeginInvoke(() =>
            {
                // Conversion might be started before delayed call.
                if (CanDropFile)
                {
                    Model = SettingsManager.LoadSettings(file);
                }
            });
            return;
        }

        if (!string.IsNullOrWhiteSpace(file))
        {
            SetSrcFile(file);
        }
    }

    private void SetSrcFile(string file)
    {
        var oldSrcFile = Model.SrcFile;

        Model.SrcFile = file;

        if (!IsSameSrcFile(oldSrcFile, file))
        {
            SrcFileChanged();
        }

        settingsPropertyGrid.Refresh();

        UpdateCommandLine();
        UpdateCategoryReset();
    }

    private static bool IsSameSrcFile(string? oldSrcFile, string? newSrcFile)
    {
        return string.Equals(GetFullPath(oldSrcFile), GetFullPath(newSrcFile), StringComparison.OrdinalIgnoreCase);

        // Path specified in the command line might be relative.
        static string? GetFullPath(string? path)
        {
            try
            {
                return string.IsNullOrEmpty(path) ? null : Path.GetFullPath(path);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
            {
                return path;
            }
        }
    }

    private void SrcFileChanged()
    {
        // Images of the previous document might have the same names.
        Model.IgnoreExisting = false;
        Model.CanResume = false;

        UpdateElapsedTime(true);
    }

    private void OutputDataReceived(object? sender, ConversionProgressEventArgs e) =>
        _handle.PostMessage(WmProgress, e);

    private void ErrorDataReceived(object? sender, ConversionErrorEventArgs e) =>
        this.InvokeIfNeeded(() =>
        {
            // Controls are enabled when conversion is completed.
            if (_isConversionActive && !Model.IsRunning)
            {
                EnableConvertControls(ControlState.Default);
            }

            UpdateFailedStatus(e.Message, e.Details, e.Page);
        });

    private void HandleErrorPages()
    {
        var errorPages = Model.ErrorPages;

        if (!errorPages.Any())
        {
            return;
        }

        var pages = IntervalUtils.ToString(errorPages);

        if (Model.IsBatchMode)
        {
            ShowErrorMessageBox(Resources.Strings.ConversionCompletedWithErrors + StringUtils.SpaceString + string.Format(Resources.Strings.NotConvertedPageNumbers, pages));
            return;
        }

        if (ShowConfirmationMessageBox(Resources.Strings.ConversionCompletedWithErrors, StringUtils.SpaceString + string.Format(Resources.Strings.NotConvertedPageNumbersConfirmToCopy, pages)))
        {
            ClipboardUtils.CopyToClipboard(pages);
        }
    }

    private void Completed(object? sender, EventArgs e)
    {
        this.InvokeIfNeeded(() =>
        {
            _isConversionActive = false;

            if (_conversionFailed && !IsCompletedWithIgnoredErrors)
            {
                // Status is not updated yet if process has failed after ignored error.
                if (_elapsedTimer.Enabled)
                {
                    UpdateRunningStatus(false);
                }
                UpdateSettingsControls();
                // Worker resets resume state after error is shown, e.g., if images deletion has failed.
                UpdateConvertButtons();
                EnableConvertControls();
                return;
            }

            UpdateRunningStatus(false);
            EnableConvertControls();
            FlashForm();

            // Reported after error message is closed otherwise.
            if (!_isErrorMessageShown)
            {
                HandleErrorPages();
            }
        });
    }

    // Exit code is always set if conversion has failed.
    private bool IsCompletedWithIgnoredErrors =>
        !_isConversionActive && Model.PublicExitCode is (ReturnCode.OK or ReturnCode.UserCancelled);

    private void LaunchFailed(object? sender, ThreadExceptionEventArgs e)
    {
        var message = e.Exception.Message.AppendDot();

        if (e.Exception is Win32Exception)
        {
            message = string.Format(Resources.Strings.Xps2ImgNotFountFormat, Environment.NewLine, message);
        }
        
        this.InvokeIfNeeded(() =>
        {
            UpdateFailedStatus(message, e.Exception.ToString());
            EnableConvertControls();
        });
    }

    private void LaunchSucceeded(object? sender, EventArgs e)
    {
        if (Model.IsDeleteMode)
        {
            return;
        }

        this.InvokeIfNeeded(() =>
        {
            // Conversion might be cancelled already.
            if (Model.IsRunning)
            {
                EnableConvertControls();
            }
        });
    }

    private void CloseFormHandler(object? sender, EventArgs e)
    {
        if (_isConversionActive || Model.IsRunning)
        {
            return;
        }

        UnregisterIdleHandler(CloseFormHandler);

        if (Model is { IsBatchMode: true, ExitCode: ReturnCode.UserCancelled })
        {
            ShowErrorMessageBox(Resources.Strings.ConversionWasAbortedByUser);
        }

        if (_preferences.ConfirmOnAfterConversion
            && Model is { ShutdownRequested: true, ShutdownType: not PostAction.Exit, IsBatchMode: false }
            && !IsShutdownConfirmed())
        {
            return;
        }

        _autoClosed = true;

        Close();
    }

    private void SettingsPropertyGridPropertySortChanged(object? sender, EventArgs e)
    {
        var propertyGrid = (PropertyGrid) sender!;
        if (propertyGrid.PropertySort == PropertySort.CategorizedAlphabetical)
        {
            propertyGrid.PropertySort = PropertySort.Categorized;
        }
    }

    private readonly string[] _forceRefreshForProperties =
    {
        Options.Properties.FileType,
        Options.Properties.PostAction,
        Options.Properties.UseFileNameAsImageName,
        Options.Properties.PreferDpiOverSize,
        Options.Properties.PageCrop
    };

    private void UpdateCategoryReset()
    {
        if (_resetToolStripButton is null)
        {
            return;
        }

        for (var i = 0; i < ResetCategories.Length; i++)
        {
            _resetToolStripButton.DropDownItems[i].Enabled = !settingsPropertyGrid.ReadOnly && settingsPropertyGrid.IsResetByCategoryEnabled(ResetCategories[i].Name);
        }

        _resetToolStripButton.Enabled = !settingsPropertyGrid.ReadOnly && ResetCategories.Any(category => settingsPropertyGrid.IsResetByCategoryEnabled(category.Name));

        settingsPropertyGrid.UpdateResetToolStripSplitButton(_resetToolStripButton);
    }
    
    private void SettingsPropertyGridPropertyValueChanged(object? sender, PropertyValueChangedEventArgs e)
    {
        var propertyDescriptor = e.ChangedItem!.PropertyDescriptor;

        var propertyName = propertyDescriptor is null ? string.Empty : propertyDescriptor.Name;

        var forceRefresh = false;
        var canResume = HasOneOf(Options.ExcludeOnResumeCheck);

        if (!canResume && propertyName != Options.Properties.IgnoreExisting && Model.IgnoreExisting)
        {
            Model.IgnoreExisting = false;
            forceRefresh = true;
        }

        if (forceRefresh || HasOneOf(_forceRefreshForProperties))
        {
            settingsPropertyGrid.Refresh();
        }

        if (propertyName == Options.Properties.SrcFile && !IsSameSrcFile((string?)e.OldValue, (string?)e.ChangedItem.Value))
        {
            SrcFileChanged();
        }

        UpdateCommandLine(canResume);
        UpdateCategoryReset();

        bool HasOneOf(IEnumerable<string> o) => o.Contains(propertyName);
    }

    private void SettingsPropertyGridSelectedObjectsChanged(object? sender, EventArgs e)
    {
        UpdateCommandLine();
        UpdateCategoryReset();
    }

    private void ClassicLookChanged(Preferences preferences) =>
        settingsPropertyGrid.ModernLook = !preferences.ClassicLook;

    private void AlwaysResumeChanged(Preferences preferences)
    {
        _activeAlwaysResume = preferences.AlwaysResume;
        if (!Model.IsRunning)
        {
            UpdateConvertButtons();
        }
    }

    private void UseFullExePathChanged(Preferences preferences)
    {
        _useFullExePath = preferences.UseFullExePath;
        UpdateCommandLine(true);
    }

    private void PreferencesToolStripButtonClick(object? sender, EventArgs e)
    {
        using (new ModalGuard())
        {
            using (new DisposableActions(() => _activeAlwaysResume = null, () => _useFullExePath = null))
            {
                using (var preferencesForm = new PreferencesForm(_preferences, Model, ClassicLookChanged, AlwaysResumeChanged, UseFullExePathChanged) { PreferencesPropertySort = _preferencesPropertySort })
                {
                    var dialogResult = preferencesForm.ShowDialog(this);

                    _preferencesPropertySort = preferencesForm.PreferencesPropertySort;

                    if (dialogResult != DialogResult.OK)
                    {
                        return;
                    }

                    _preferences = preferencesForm.Preferences;

                    ApplyPreferences(true);
                }
            }
        }
    }

    private void ShowCommandLineToolStripButtonClick(object? sender, EventArgs e)
    {
        IsCommandLineVisible = !IsCommandLineVisible;
        UpdateShowCommandLineCommand();
    }

    private void BrowseConvertedImages() =>
        Explorer.Browse(ConvertedImagesFolder);

    private void BrowseConvertedImagesToolStripButtonClick(object? sender, EventArgs e) =>
        BrowseConvertedImages();

    private void DeleteImagesToolStripMenuItemClick(object? sender, EventArgs e) =>
        ExecuteDeleteImages();

    private void ConvertContextMenuStripOpening(object? sender, CancelEventArgs e) =>
        UpdateConvertContextMenu();

    private void UpdateConvertContextMenu()
    {
        var menu = convertContextMenuStrip;

        menu.Renderer = settingsPropertyGrid.ToolStripRenderer;
        
        convertToolStripMenuItem.Text = Resources.Strings.Launch;
        resumeToolStripMenuItem.Text = Resources.Strings.Resume;
        deleteImagesToolStripMenuItem.Text = Resources.Strings.DeleteImages;

        var items = new[] { convertToolStripMenuItem, resumeToolStripMenuItem };

        Array.ForEach(items, menu.Items.Remove);

        if(!Model.CanResume)
        {
            menu.Items.Insert(0, convertToolStripMenuItem);
            return;
        }

        var index = 0;
        Array.ForEach(_preferences.AlwaysResume ? items.Reverse().ToArray() : items, i => menu.Items.Insert(index++, i));
    }

    private bool _autoClosed;
    private bool _isBatchLaunched;

    private bool? _activeAlwaysResume;
    private bool? _useFullExePath;
}
