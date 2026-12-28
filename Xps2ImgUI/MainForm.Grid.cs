using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Utils.UI;

using Xps2ImgUI.Controls;
using Xps2ImgUI.Controls.Data;
using Xps2ImgUI.Controls.PropertyGridEx;
using Xps2ImgUI.Controls.PropertyGridEx.ToolStripEx;

using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;
using Xps2ImgUI.Utils.UI.Taskbar;

namespace Xps2ImgUI;

public partial class MainForm
{
    private void AdjustPropertyGrid()
    {
        settingsPropertyGrid.AutoCompleteSettings = new[]
        {
            new PropertyGridEx.EditAutoComplete(Options.Properties.SrcFile, AutoCompleteSource.FileSystem),
            new PropertyGridEx.EditAutoComplete(Options.Properties.OutDir,  AutoCompleteSource.FileSystemDirectories)
        };

        settingsPropertyGrid.UseF4OnDoubleClickForProperties = new[]
        {
            Options.Properties.SrcFile,
            Options.Properties.OutDir,
            Options.Properties.Pages,
            Options.Properties.RequiredSize,
            Options.Properties.CpuAffinity
        };
        
        settingsPropertyGrid.DragDrop += MainFormDragDrop;
        settingsPropertyGrid.DragEnter += MainFormDragEnter;

        settingsPropertyGrid.DocLines = 9;

        // Remove Property Pages.
        settingsPropertyGrid.RemoveLastToolStripItem();

        // Reset Settings.
        settingsPropertyGrid.ResetAllAction = () => Model.Reset();

        // Reset: the default click resets all options, the drop-down mirrors the grid context menu.
        _resetToolStripButton = settingsPropertyGrid.AddToolStripSplitButton(Glyphs.Reset, () => Resources.Strings.Reset, delegate { settingsPropertyGrid.ResetAllAction!(); }, settingsPropertyGrid.CreateResetToolStripButtonItems(ResetCategoryItems()));
        _resetToolStripButton.DropDownOpening += delegate { UpdateCategoryReset(); };

        // Load/Save Settings.
        _loadToolStripButton = settingsPropertyGrid.AddToolStripSplitButton(Glyphs.LoadSettings, () => Resources.Strings.LoadSettings, delegate { ModalAction(() => Model = SettingsManager.LoadSettings()); },
            new ToolStripButtonItem(() => Resources.Strings.SaveSettings, delegate { ModalAction(() => SettingsManager.SaveSettings(Model)); })
        );

        // Separator.
        settingsPropertyGrid.AddToolStripSeparator();

        // Explorer/Browse.
        ToolStripButtonItem xpsCopyButton, xpsBrowseButton;
        settingsPropertyGrid.AddToolStripSplitButton(Glyphs.BrowseImages, () => BrowseImagesButtonText, BrowseConvertedImagesToolStripButtonClick,
            new ToolStripButtonItem(() => Resources.Strings.BrowseImagesFolder, delegate { BrowseConvertedImages(); }),
            xpsBrowseButton = new ToolStripButtonItem(() => Resources.Strings.BrowseXPSFile, delegate { Explorer.Browse(Model.SrcFile!); }),
            new ToolStripButtonItem(),
            new ToolStripButtonItem(() => Resources.Strings.CopyImagesFolderPathToClipboard, delegate { ClipboardUtils.CopyToClipboard(ConvertedImagesFolder); }),
            xpsCopyButton = new ToolStripButtonItem(() => Resources.Strings.CopyXPSFilePathToClipboard, delegate { ClipboardUtils.CopyToClipboard(Model.SrcFile!); })
        ).DropDownOpening += (s, a) => xpsCopyButton.ToolStripItem!.Enabled = xpsBrowseButton.ToolStripItem!.Enabled = !string.IsNullOrEmpty(Model.SrcFile);

        // Help.
        _updatesToolStripButtonItem = new ToolStripButtonItem(() => Resources.Strings.CheckForUpdates, delegate { CheckForUpdates(); });

        settingsPropertyGrid.AddToolStripSplitButton(Glyphs.Help, () => Resources.Strings.Help, delegate { ShowHelp(); }, _updatesToolStripButtonItem,
            new ToolStripButtonItem(),
            new ToolStripButtonItem(() => Resources.Strings.About, delegate
            {
                ModalAction(() =>
                {
                    using (var aboutForm = new AboutForm { CheckForUpdatesEnabled = CheckForUpdatesEnabled })
                    {
                        aboutForm.ShowDialog(this);
                        if (aboutForm.CheckForUpdates)
                        {
                            CheckForUpdates();
                        }
                    }
                });
            })).Alignment = ToolStripItemAlignment.Right;

        // Separator.
        settingsPropertyGrid.AddToolStripSeparator(true);

        // Preferences.
        var preferencesToolStripSplitButton = settingsPropertyGrid.AddToolStripSplitButton(Glyphs.Preferences, () => Resources.Strings.Preferences, PreferencesToolStripButtonClick);
        preferencesToolStripSplitButton.Alignment = ToolStripItemAlignment.Right;

        _shortenExtensionToolStripMenuItem = new ToolStripMenuItemEx(() => Resources.Strings.ShortenImageExtension) { CheckOnClick = true, Checked = _preferences.ShortenExtension };
        _shortenExtensionToolStripMenuItem.CheckedChanged += delegate
        {
            // Resume should be kept if menu is only updated on opening.
            if (_preferences.ShortenExtension == _shortenExtensionToolStripMenuItem.Checked)
            {
                return;
            }

            _preferences.ShortenExtension = _shortenExtensionToolStripMenuItem.Checked;
            Model.ShortenExtension = _preferences.ShortenExtension;
            UpdateCommandLine();
        };

        var autoSaveSettingsToolStripMenuItem = new ToolStripMenuItemEx(() => Resources.Strings.AutoSaveSettings) { CheckOnClick = true, Checked = _preferences.AutoSaveSettings };
        autoSaveSettingsToolStripMenuItem.CheckedChanged += delegate
        {
            _preferences.AutoSaveSettings = autoSaveSettingsToolStripMenuItem.Checked;
        };

        var browseConfigurationFileToolStripMenuItem = new ToolStripMenuItemEx(() => Resources.Strings.BrowseConfigurationFile);
        browseConfigurationFileToolStripMenuItem.Click += delegate { SettingsManager.BrowseSettingsFile(); };

        preferencesToolStripSplitButton.DropDownItems.Add(_shortenExtensionToolStripMenuItem);
        preferencesToolStripSplitButton.DropDownItems.Add(new ToolStripSeparator());
        preferencesToolStripSplitButton.DropDownItems.Add(autoSaveSettingsToolStripMenuItem);
        preferencesToolStripSplitButton.DropDownItems.Add(new ToolStripSeparator());
        preferencesToolStripSplitButton.DropDownItems.Add(browseConfigurationFileToolStripMenuItem);

        preferencesToolStripSplitButton.DropDownOpening += delegate
        {
            autoSaveSettingsToolStripMenuItem.Checked = _preferences.AutoSaveSettings;
            _shortenExtensionToolStripMenuItem.Checked = _preferences.ShortenExtension;
        };

        preferencesToolStripSplitButton.Enabled = Model.IsUserMode;

        // Separator.
        settingsPropertyGrid.AddToolStripSeparator(true);

        // Show Command Line.
        _showCommandLineToolStripButton = settingsPropertyGrid.AddToolStripSplitButton(Glyphs.ShowCommandLine, GetShowCommandLineToolTipText, ShowCommandLineToolStripButtonClick,
            GetCommandLineMenuItems()
                .TakeWhile(mid => !mid.Checkable)
                .Select(mid => mid.IsSeparator ? new ToolStripButtonItem() : new ToolStripButtonItem(mid.Title, mid.Command))
                .ToArray()
        );

        var useFullExePathMenuItemDescriptor = GetCommandLineMenuItems().Last();
        Debug.Assert(useFullExePathMenuItemDescriptor.Checkable);
        var useFullExePathToolStripMenuItem  = new ToolStripMenuItemEx(useFullExePathMenuItemDescriptor.Title);

        _showCommandLineToolStripButton.DropDownItems.Add(useFullExePathToolStripMenuItem);
        useFullExePathMenuItemDescriptor.SetupChecked(useFullExePathToolStripMenuItem);

        commandLineTextBox.ContextMenuStripGetter  = GetCommandLineTextBoxContextMenuStrip;
        commandLineTextBox.ToolStripRendererGetter = () => settingsPropertyGrid.ToolStripRenderer;

        _showCommandLineToolStripButton.Alignment = ToolStripItemAlignment.Right;

        UpdateShowCommandLineCommand();
        UpdateCategoryReset();

        CheckForUpdatesEnabled = Model.IsUserMode;

        void ModalAction(Action action)
        {
            using (new ModalGuard())
            {
                action();
            }
        }
    }

    private ContextMenuStrip GetCommandLineTextBoxContextMenuStrip()
    {
        var contextMenuStrip = new ContextMenuStrip();
        Action updateEnabled = delegate { };

        foreach (var menuItemDescriptor in GetCommandLineTextBoxMenuItems().Concat(GetCommandLineMenuItems()))
        {
            var mid = menuItemDescriptor;
            var toolStripItem = contextMenuStrip.Items.Add(mid.IsSeparator ? "-" : mid.Title(), null, mid.Command);
            updateEnabled += () => toolStripItem.Enabled = mid.Enabled;
            mid.SetupChecked(toolStripItem);

            // Menu is kept open on check, which changes the command line and so clears its selection.
            if (toolStripItem is ToolStripMenuItem toolStripMenuItem)
            {
                toolStripMenuItem.CheckedChanged += delegate { updateEnabled(); };
            }
        }

        updateEnabled();

        return contextMenuStrip;
    }

    private IEnumerable<MenuItemDescriptor> GetCommandLineTextBoxMenuItems()
    {
        yield return new MenuItemDescriptor(() => Resources.Strings.ClipboardCopy, () => ClipboardUtils.CopyToClipboard(commandLineTextBox.SelectedText), enabledGetter: () => commandLineTextBox.SelectionLength > 0);
        yield return new MenuItemDescriptor();
        yield return new MenuItemDescriptor(() => Resources.Strings.ClipboardSelectAll, () => commandLineTextBox.SelectAll(), enabledGetter: () => commandLineTextBox.SelectionLength != commandLineTextBox.TextLength);
        yield return new MenuItemDescriptor();
    }

    private IEnumerable<MenuItemDescriptor> GetCommandLineMenuItems()
    {
        yield return new MenuItemDescriptor(() => Resources.Strings.CopyCommandLineToClipboard, () => ClipboardUtils.CopyToClipboard(commandLineTextBox.Text));
        yield return new MenuItemDescriptor(() => Resources.Strings.CopyUICommandLineToClipboard, () => ClipboardUtils.CopyToClipboard(_uiCommandLine));
        yield return new MenuItemDescriptor();
        yield return new MenuItemDescriptor(() => Resources.Strings.CopyUIBatchCommandLineToClipboard, () => ClipboardUtils.CopyToClipboard(() => GetCopyBatchText(true)));
        yield return new MenuItemDescriptor(() => Resources.Strings.CopyUIBatchCommandLineWithoutErrorHandlingToClipboard, () => ClipboardUtils.CopyToClipboard(() => GetCopyBatchText(false)));
        yield return new MenuItemDescriptor();
        yield return new MenuItemDescriptor(() => Resources.Strings.CopyCommandUseFullExePathName, null, () => _preferences.UseFullExePath, isChecked => { _preferences.UseFullExePath = isChecked; UpdateCommandLine(true); });

        string GetCopyBatchText(bool eh) =>
            string.Format(Resources.Strings.UIBatchCommandLineFormat + (eh ? Resources.Strings.UIBatchCommandLineErrorHandling : string.Empty), _uiCommandLine);
    }

    private ToolStripSplitButton? _resetToolStripButton;
    private ToolStripButtonItem _updatesToolStripButtonItem = null!;
    private ToolStripSplitButton _loadToolStripButton = null!;
    private ToolStripSplitButton _showCommandLineToolStripButton = null!;
    private ToolStripMenuItem _shortenExtensionToolStripMenuItem = null!;

    private static readonly ResetCategory[] ResetCategories =
    [
        new(Options.Categories.Parameters, static () => Xps2Img.Shared.Resources.Strings.Options_ParametersCategory),
        new(Options.Categories.Options,    static () => Xps2Img.Shared.Resources.Strings.Options_OptionsCategory)
    ];

    private ToolStripButtonItem[] ResetCategoryItems() =>
        ResetCategories
            .Select(category => new ToolStripButtonItem(
                () => settingsPropertyGrid.GetResetCategoryText(category.Name, category.Label()),
                delegate { PropertyGridResetGroupCallback(category.Label(), false); }))
            .ToArray();

    private ThumbButtonManager? _thumbButtonManager;

    private ThumbButton? _thumbButton;
    private ThumbButton? _thumbButtonBrowse;
}
