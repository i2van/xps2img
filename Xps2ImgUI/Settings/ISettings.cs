using System;

namespace Xps2ImgUI.Settings;

internal interface ISettings
{
    object GetSettings();
    void SetSettings(object? serialized);
    Type GetSettingsType();
}
