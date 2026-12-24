using System;
using System.IO;
using System.Threading.Tasks;
using System.Xml.Serialization;

using Xps2ImgUI.Settings;

namespace Xps2ImgTests;

public sealed class PreferencesTests
{
    // A week is more than AddMonths might lose at the end of month.
    [Test]
    [Arguments(Preferences.CheckInterval.Never,     -12, 0,  false)]
    [Arguments(Preferences.CheckInterval.Monthly,   -1,  7,  false)]
    [Arguments(Preferences.CheckInterval.Monthly,   -1,  -7, true)]
    [Arguments(Preferences.CheckInterval.Quarterly, -3,  7,  false)]
    [Arguments(Preferences.CheckInterval.Quarterly, -3,  -7, true)]
    [Arguments(Preferences.CheckInterval.Quarterly, 0,   1,  true)] // Clock was wrong.
    public async Task ShouldCheckForUpdates_DependsOnInterval(Preferences.CheckInterval checkInterval, int months, int days, bool expected)
    {
        var preferences = new Preferences
        {
            CheckForUpdates       = checkInterval,
            LastCheckedForUpdates = DateTime.UtcNow.AddMonths(months).AddDays(days)
        };

        await Assert.That(preferences.ShouldCheckForUpdates).IsEqualTo(expected);
    }

    [Test]
    [Arguments(Preferences.CheckInterval.Never,     false)]
    [Arguments(Preferences.CheckInterval.Quarterly, true)]
    public async Task ShouldCheckForUpdates_IfNeverChecked(Preferences.CheckInterval checkInterval, bool expected) =>
        await Assert.That(new Preferences { CheckForUpdates = checkInterval }.ShouldCheckForUpdates).IsEqualTo(expected);

    [Test]
    [Arguments("Never",     Preferences.CheckInterval.Never)]
    [Arguments("Quarterly", Preferences.CheckInterval.Quarterly)]
    [Arguments("Weekly",    Preferences.CheckInterval.Monthly)] // Removed interval.
    public async Task Deserialize_KeepsSettingsIfIntervalIsUnknown(string value, Preferences.CheckInterval expected)
    {
        using var reader = new StringReader($"<Preferences><ClassicLook>true</ClassicLook><CheckForUpdates>{value}</CheckForUpdates></Preferences>");

        var preferences = (Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(reader)!;

        await Assert.That(preferences.CheckForUpdates).IsEqualTo(expected);
        await Assert.That(preferences.ClassicLook).IsTrue();
    }

    [Test]
    public async Task Serialize_RoundTripsInterval()
    {
        var serializer = new XmlSerializer(typeof(Preferences));

        using var writer = new StringWriter();
        serializer.Serialize(writer, new Preferences { CheckForUpdates = Preferences.CheckInterval.Quarterly });

        using var reader = new StringReader(writer.ToString());
        var preferences = (Preferences)serializer.Deserialize(reader)!;

        await Assert.That(preferences.CheckForUpdates).IsEqualTo(Preferences.CheckInterval.Quarterly);
    }
}
