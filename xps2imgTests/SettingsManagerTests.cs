using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

using Xps2ImgUI;
using Xps2ImgUI.Settings;

namespace Xps2ImgTests;

public sealed class SettingsManagerTests
{
    private sealed class TestSettings(MainForm.Settings? settings) : ISettings
    {
        public MainForm.Settings? Value { get; private set; } = settings;

        public object GetSettings() => Value!;
        public void SetSettings(object? serialized) => Value = (MainForm.Settings?)serialized;
        public Type GetSettingsType() => typeof(MainForm.Settings);
    }

    [Test]
    public async Task SerializeSettings_RoundTrips()
    {
        // Otherwise the user settings would be overwritten.
        await Assert.That(SettingsManager.IsPortable).IsTrue();

        // Output folder is shared with the application.
        var settingsFile = Path.Combine(AppContext.BaseDirectory, Program.ProductName + "UI.settings");
        var originalSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;

        TestSettings deserialized;
        try
        {
            deserialized = RoundTrip();
        }
        finally
        {
            if (originalSettings is null)
            {
                File.Delete(settingsFile);
            }
            else
            {
                File.WriteAllBytes(settingsFile, originalSettings);
            }
        }

        await Assert.That(deserialized.Value).IsNotNull();
        await Assert.That(deserialized.Value!.PropertySort).IsEqualTo(PropertySort.Alphabetical);
        await Assert.That(deserialized.Value.CommandLine).IsEqualTo("-r 1");
        await Assert.That(deserialized.Value.Preferences!.ClassicLook).IsTrue();
        await Assert.That(deserialized.Value.MainFormState!.Location).IsEqualTo(new Point(10, 20));
    }

    private static TestSettings RoundTrip()
    {
        SettingsManager.SerializeSettings(new TestSettings(new MainForm.Settings
        {
            PropertySort  = PropertySort.Alphabetical,
            CommandLine   = "-r 1",
            Preferences   = new Preferences { ClassicLook = true },
            MainFormState = new FormState { Location = new Point(10, 20) }
        }));

        var deserialized = new TestSettings(null);
        SettingsManager.DeserializeSettings(deserialized);

        return deserialized;
    }
}
