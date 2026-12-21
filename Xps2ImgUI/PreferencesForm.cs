using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using CommandLine.Utils;

using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Localization;
using Xps2Img.Shared.Localization.Forms;

using Xps2ImgLib.Utils.Disposables;

using Xps2ImgUI.Controls;
using Xps2ImgUI.Controls.PropertyGridEx.ToolStripEx;

using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI
{
    public partial class PreferencesForm : Form, IFormLocalization
    {
        private readonly Action<Preferences> _classicLookChanged;
        private readonly Action<Preferences> _alwaysResumeChanged;
        private readonly Action<Preferences> _useFullExePathChanged;

        private readonly ChangesTracker _changesTracker;

        private readonly Preferences _originalPreferences;

        private readonly Xps2ImgModel _model;

        private ToolStripSplitButton _resetToolStripButton;
        private ToolStripSplitButton _languageToolStripSplitButton;

        private static readonly (string Category, Func<string> Label)[] ResetCategories =
        {
            (Preferences.Categories.Interface,     () => Resources.Strings.Preferences_InterfaceCategory),
            (Preferences.Categories.Conversion,    () => Resources.Strings.Preferences_ConversionCategory),
            (Preferences.Categories.Confirmations, () => Resources.Strings.Preferences_ConfirmationsCategory),
            (Preferences.Categories.Updates,       () => Resources.Strings.Preferences_UpdatesCategory)
        };

        private bool IsRunning =>
            _model.IsStopPending || _model.IsRunning;

        public PreferencesForm(Preferences preferences, Xps2ImgModel model, Action<Preferences> classicLookChanged, Action<Preferences> alwaysResumeChanged, Action<Preferences> useFullExePathChanged)
        {
            InitializeComponent();

            _model = model;

            SubscribeToModelEvents();

            Preferences = _originalPreferences = preferences;

            _classicLookChanged = classicLookChanged;
            _alwaysResumeChanged = alwaysResumeChanged;
            _useFullExePathChanged = useFullExePathChanged;

            _changesTracker = new ChangesTracker(this);

            this.EnableFormLocalization();
            preferencesPropertyGrid.AdjustHeight(this, 19);
        }

        private void SubscribeToModelEvents()
        {
            _model.Completed += ModelEvent;
            _model.LaunchFailed += ModelEvent;
            _model.LaunchSucceeded += ModelEvent;
        }

        private void UnsubscribeFromModelEvents()
        {
            _model.Completed -= ModelEvent;
            _model.LaunchFailed -= ModelEvent;
            _model.LaunchSucceeded -= ModelEvent;
        }

        private void ModelEvent(object sender, EventArgs eventArgs)
        {
            SetReadOnly();
            EnableButtons();
        }

        private void SetReadOnly()
        {
            ReflectionUtils.SetReadOnly<Preferences>(IsRunning, Preferences.Properties.ShortenExtension);
            _languageToolStripSplitButton.Enabled = !IsRunning;

            preferencesPropertyGrid.Refresh();
        }

        protected override void OnLoad(EventArgs e)
        {
            this.RemoveSystemMenuDisabledItems();

            preferencesPropertyGrid.ResetGroupCallback = PropertyGridResetGroupCallback;
            preferencesPropertyGrid.ResetAllAction = ResetAll;

            preferencesPropertyGrid.ResetByCategoryFilter = ResetByCategory;

            preferencesPropertyGrid.ModernLook = !Preferences.ClassicLook;
            preferencesPropertyGrid.RemoveLastToolStripItem();

            // Reset: the default click clears all preferences, the drop-down mirrors the grid context menu.
            _resetToolStripButton = preferencesPropertyGrid.AddToolStripSplitButton(
                Resources.Images.Eraser,
                () => Resources.Strings.ResetToDefaults,
                delegate { preferencesPropertyGrid.ResetAllAction(); },
                preferencesPropertyGrid.CreateResetToolStripButtonItems(ResetCategoryItems()));
            _resetToolStripButton.DropDownOpening += delegate { UpdateResetCategoryItems(); };

            // Languages.
            _languageToolStripSplitButton = preferencesPropertyGrid.AddToolStripSplitButton(
                () => string.Format(Resources.Strings.Preferences_ApplicationLanguageName, GetLanguageName(Preferences.ApplicationLanguage)),
                () => GetLanguageImage(Preferences.ApplicationLanguage),
                LanguageToolStripSplitButtonClick
            );

            _languageToolStripSplitButton.Alignment = ToolStripItemAlignment.Right;
            _languageToolStripSplitButton.DropDownOpening += delegate { UpdateLanguagesList(_languageToolStripSplitButton); };

            preferencesPropertyGrid.DocLines = 5;
            preferencesPropertyGrid.MoveSplitterByPercent(50);

            preferencesPropertyGrid.ExpandAllGridItems();
            preferencesPropertyGrid.SelectFirstGridItem(focusEdit: false);

            SetReadOnly();

            EnableButtons();

            preferencesPropertyGrid.PropertySort = _preferencesPropertySort;

            base.OnLoad(e);

            bool ResetByCategory(PropertyInfo propertyInfo) =>
                propertyInfo.Name != Preferences.Properties.ApplicationLanguage &&
                (!IsRunning || propertyInfo.Name != Preferences.Properties.ShortenExtension);

            void LanguageToolStripSplitButtonClick(object sender, EventArgs _)
            {
                var toolStripSplitButton = (ToolStripSplitButton)sender;
                UpdateLanguagesList(toolStripSplitButton);
                toolStripSplitButton.DropDown.Show();
            }
        }

        private static string GetLanguageName(LanguagesSupported languageSupported) =>
            Xps2Img.Shared.Resources.Strings.ResourceManager.GetString($"LanguagesSupported_{languageSupported}Value");

        private static Image GetLanguageImage(LanguagesSupported languageSupported) =>
            (Image)Resources.Images.ResourceManager.GetObject(languageSupported.ToString());

        private void UpdateLanguagesList(ToolStripDropDownItem toolStripSplitButton)
        {
            toolStripSplitButton.DropDown.Items.Clear();

            foreach (var languageSupported in Enum.GetValues(typeof(LanguagesSupported)).Cast<LanguagesSupported>().Where(ls => ls != Preferences.ApplicationLanguage))
            {
                var languageSupportedLocal = languageSupported;

                var toolStripMenuItemEx = new ToolStripMenuItemEx(
                    () => GetLanguageName(languageSupportedLocal),
                    updateImage: () => GetLanguageImage(languageSupportedLocal));

                toolStripMenuItemEx.Click += OnToolStripMenuItemExOnClick;

                toolStripSplitButton.DropDown.Items.Add(toolStripMenuItemEx);

                void OnToolStripMenuItemExOnClick(object sender, EventArgs e)
                {
                    Preferences.ApplicationLanguage = languageSupportedLocal;
                    ChangeCulture();
                    EnableButtons();
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            UnsubscribeFromModelEvents();

            if (DialogResult != DialogResult.Cancel)
            {
                return;
            }

            _changesTracker.NotifyIfChanged(resetAll: true);
        }

        private ToolStripButtonItem[] ResetCategoryItems() =>
            ResetCategories
                .Select(category => new ToolStripButtonItem(
                    () => preferencesPropertyGrid.GetResetCategoryText(category.Category, category.Label()),
                    delegate { PropertyGridResetGroupCallback(category.Label(), false); }))
                .ToArray();

        private void UpdateResetCategoryItems()
        {
            for (var i = 0; i < ResetCategories.Length; i++)
            {
                _resetToolStripButton.DropDownItems[i].Enabled = preferencesPropertyGrid.IsResetByCategoryEnabled(ResetCategories[i].Category);
            }

            preferencesPropertyGrid.UpdateResetToolStripSplitButton(_resetToolStripButton);
        }

        private bool PropertyGridResetGroupCallback(string label, bool check)
        {
            if (check)
            {
                return preferencesPropertyGrid.IsResetByCategoryEnabled(label);
            }

            var changesTracker = new ChangesTracker(this);

            using (new DisposableAction(() => changesTracker.NotifyIfChanged(() => preferencesPropertyGrid.SelectGridItem(Resources.Strings.Preferences_InterfaceCategory))))
            {
                preferencesPropertyGrid.ResetByCategory(label);
            }

            EnableButtons();

            return true;
        }
        
        protected override void OnHelpRequested(HelpEventArgs e)
        {
            e.Handled = true;
            ShowHelp();
        }

        public void UICultureChanged()
        {
            Text = Resources.Strings.Preferences_Title;

            okButton.Text = Xps2Img.Shared.Resources.Strings.OK;
            cancelButton.Text = Xps2Img.Shared.Resources.Strings.Cancel;

            preferencesPropertyGrid.RefreshLocalization();
        }

        private void ResetAll()
        {
            var oldShortenExtension = Preferences.ShortenExtension;

            var changesTracker = new ChangesTracker(this);

            using (new DisposableAction(() => changesTracker.NotifyIfChanged(() => preferencesPropertyGrid.UpdateToolStripToolTip())))
            {
                Preferences.Reset(pi => pi.Name != Preferences.Properties.ApplicationLanguage);

                if (IsRunning)
                {
                    Preferences.ShortenExtension = oldShortenExtension;
                }
            }

            preferencesPropertyGrid.Refresh();

            _resetToolStripButton.Enabled = false;

            EnableOK();
        }

        private void PreferencesPropertyGridPropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            // ReSharper disable once PossibleNullReferenceException
            var name = e.ChangedItem.PropertyDescriptor.Name;

            if (name == Preferences.Properties.ClassicLook)
            {
                ChangePropertyGridLook();
            }

            if (name == Preferences.Properties.AlwaysResume)
            {
                ChangePropertyAlwaysResume();
            }

            if (name == Preferences.Properties.UseFullExePath)
            {
                ChangePropertyUseFullExePath();
            }

            EnableButtons();
        }

        private void ChangePropertyGridLook()
        {
            preferencesPropertyGrid.ModernLook = !Preferences.ClassicLook;
            _classicLookChanged?.Invoke(Preferences);
        }

        private void ChangePropertyAlwaysResume() =>
            _alwaysResumeChanged?.Invoke(Preferences);

        private void ChangePropertyUseFullExePath() =>
            _useFullExePathChanged?.Invoke(Preferences);

        private void ChangeCulture() =>
            LocalizationManager.SetUICulture((int)Preferences.ApplicationLanguage);

        private void PreferencesFormHelpButtonClicked(object sender, CancelEventArgs e)
        {
            e.Cancel = true;

            ShowHelp();
        }

        public Preferences Preferences
        {
            get => (Preferences)preferencesPropertyGrid.SelectedObject;
            private set => preferencesPropertyGrid.SelectedObject = value.DeepClone();
        }

        private PropertySort _preferencesPropertySort;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public PropertySort PreferencesPropertySort
        {
            get => preferencesPropertyGrid.PropertySort;
            set => _preferencesPropertySort = value != PropertySort.NoSort ? value : PreferencesPropertySort;
        }

        private bool PreferencesDifferFrom(Preferences preferences) =>
            !Preferences.Equals(preferences, IsRunning);

        // ReSharper disable once InconsistentNaming
        private void EnableOK() =>
            okButton.Enabled = PreferencesDifferFrom(_originalPreferences);

        private void EnableReset()
        {
            var enableReset = preferencesPropertyGrid.IsResetAllEnabled();

            _resetToolStripButton.Enabled = preferencesPropertyGrid.IsResetAllEnabled();

            if (!enableReset)
            {
                preferencesPropertyGrid.Focus();
            }
        }

        private void EnableButtons()
        {
            EnableOK();
            EnableReset();
        }

        private void ShowHelp()
        {
            if (!HelpUtils.ShowPropertyHelp(preferencesPropertyGrid))
            {
                HelpUtils.ShowHelpTopicId(HelpUtils.HelpTopicPreferences);
            }
        }
    }
}
