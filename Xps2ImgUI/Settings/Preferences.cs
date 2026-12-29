using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;

using CommandLine.Utils;

using Xps2Img.Shared.Enums;
using Xps2Img.Shared.TypeConverters;
using Xps2Img.Shared.TypeEditors;

namespace Xps2ImgUI.Settings;

[Serializable]
public sealed partial class Preferences
{
    [DefaultValue(LanguagesSupported.English)]
    [Browsable(false)]
    public LanguagesSupported ApplicationLanguage { get; set; }

    [Category(Categories.Interface)]
    [DefaultValue(false)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool AutoCompleteFilenames { get; set; }

    [Category(Categories.Interface)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool AutoSaveSettings { get; set; }

    [Category(Categories.Interface)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool UseFullExePath { get; set; }

    [Category(Categories.Interface)]
    [DefaultValue(false)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool ClassicLook { get; set; }

    [Category(Categories.Interface)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool ShowElapsedTimeAndStatistics { get; set; }

    [Category(Categories.Interface)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool FlashWhenCompleted { get; set; }

    [Category(Categories.Confirmations)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool ConfirmOnAfterConversion { get; set; }

    [Category(Categories.Confirmations)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool ConfirmOnDelete { get; set; }

    [Category(Categories.Confirmations)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool ConfirmOnExit { get; set; }

    [Category(Categories.Confirmations)]
    [DefaultValue(false)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool ConfirmOnStop { get; set; }

    [Category(Categories.Conversion)]
    [DefaultValue(false)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool AlwaysResume { get; set; }

    [Category(Categories.Conversion)]
    [DefaultValue(true)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool SuggestResume { get; set; }

    [ReadOnly(false)]
    [Category(Categories.Conversion)]
    [DefaultValue(false)]
    [TypeConverter(typeof(YesNoConverter))]
    [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
    public bool ShortenExtension { get; set; }

    [Category(Categories.Updates)]
    [DefaultValue(CheckInterval.Monthly)]
    [XmlIgnore]
    public CheckInterval CheckForUpdates { get; set; }

    // Unknown value, e.g., Weekly of the previous versions, should not discard all the settings.
    [Browsable(false)]
    [XmlElement(nameof(CheckForUpdates))]
    public string CheckForUpdatesSerialized
    {
        get => CheckForUpdates.ToString();
        set => CheckForUpdates = Enum.TryParse<CheckInterval>(value, out var checkInterval) && Enum.IsDefined(checkInterval)
                                    ? checkInterval
                                    : CheckInterval.Monthly;
    }

    [Browsable(false)]
    [DefaultValue(null)]
    public DateTime? LastCheckedForUpdates { get; set; }

    [Browsable(false)]
    public bool ShouldCheckForUpdates
    {
        get
        {
            if (CheckForUpdates == CheckInterval.Never)
            {
                return false;
            }

            var now = DateTime.UtcNow;

            // Last check is in the future if system clock was wrong.
            return LastCheckedForUpdates is not { } lastChecked ||
                   lastChecked > now ||
                   lastChecked.AddMonths(CheckForUpdates == CheckInterval.Quarterly ? 3 : 1) <= now;
        }
    }

    [Browsable(false)]
    public int WaitForShutdownSeconds => 45;

    public Preferences() =>
        Reset();

    public void Reset(Func<PropertyInfo, bool>? propertyFilter = null)
    {
        var lastCheckedForUpdates = LastCheckedForUpdates;
        ReflectionUtils.SetDefaultValues(this, propertyFilter);
        LastCheckedForUpdates = lastCheckedForUpdates;
    }

    public Preferences Clone() =>
        (Preferences)MemberwiseClone();

    public bool Equals(Preferences? preferences, bool mask) =>
        preferences is not null &&
        ((GetHashCode() ^ preferences.GetHashCode()) & (mask ? FieldsMask : -1)) == 0;

    private const int FieldsMask = ~(-1 << 15);

    private IEnumerable<bool> Fields
    {
        get
        {
            yield return AutoSaveSettings;
            yield return ClassicLook;
            yield return ShowElapsedTimeAndStatistics;
            yield return FlashWhenCompleted;
            yield return ConfirmOnAfterConversion;
            yield return ConfirmOnDelete;
            yield return ConfirmOnExit;
            yield return ConfirmOnStop;
            yield return AlwaysResume;
            yield return SuggestResume;
            yield return AutoCompleteFilenames;
            yield return CheckForUpdates == CheckInterval.Never;
            yield return CheckForUpdates == CheckInterval.Monthly;
            yield return CheckForUpdates == CheckInterval.Quarterly;
            yield return UseFullExePath;
            yield return ShortenExtension; // 15th bit. Change FieldsMask if new fields are added before.
            yield return ApplicationLanguage == LanguagesSupported.English; // Add more languages here.
            yield return ApplicationLanguage == LanguagesSupported.Ukrainian;
        }
    }

    public override int GetHashCode()
    {
        var position = 0;
        return Fields.Aggregate(0, (current, field) => current | (field ? 1 : 0) << position++);
    }
}
