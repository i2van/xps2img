using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using CommandLine;

using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;

namespace Xps2ImgUI
{
    public partial class MainForm
    {
        [Serializable]
        public class Settings
        {
            public PropertySort PropertySort { get; set; }
            public PropertySort PreferencesPropertySort { get; set; }
            public bool ShowCommandLine { get; set; }
            public string CommandLine { get; set; }
            public Preferences Preferences { get; set; }
            public FormState MainFormState { get; set; }
        }

        private PropertySort _preferencesPropertySort;
        private Preferences _preferences = new Preferences();

        private static FormState GetFormState(Form form)
        {
            var bounds = form.WindowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;

            return new FormState
            {
                Location = bounds.Location
            };
        }

        private void SetFormState(Form form, FormState formState)
        {
            if (formState == null)
            {
                return;
            }

            var bounds = new Rectangle(formState.Location, new Size(Width, Height));

            if (!Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds)))
            {
                return;
            }

            form.StartPosition = FormStartPosition.Manual;
            form.Location = formState.Location;
        }

        public object GetSettings() =>
            new Settings
            {
                PropertySort = settingsPropertyGrid.PropertySort,
                PreferencesPropertySort = _preferencesPropertySort,
                ShowCommandLine = IsCommandLineVisible,
                CommandLine = _preferences.AutoSaveSettings ? Model.FormatCommandLineForSave() : null,
                Preferences = _preferences,
                MainFormState = GetFormState(this)
            };

        public void SetSettings(object serialized)
        {
            var settings = (Settings)serialized;
            settingsPropertyGrid.PropertySort = settings.PropertySort;
            _preferencesPropertySort = settings.PreferencesPropertySort;
            IsCommandLineVisible = settings.ShowCommandLine;
            _preferences = settings.Preferences ?? new Preferences();
            if (!string.IsNullOrEmpty(settings.CommandLine))
            {
                Model = new Xps2ImgModel(Parser.Parse<UIOptions>(settings.CommandLine, true));
            }
            SetFormState(this, settings.MainFormState);
        }

        public Type GetSettingsType() =>
            typeof(Settings);
    }
}
