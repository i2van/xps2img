using System;
using System.Globalization;
using System.Reflection;
using System.Threading;

namespace Xps2Img.Shared.Localization
{
    public static class LocalizationManager
    {
        public static event EventHandler UICultureChanged;

        private static readonly FieldInfo UserDefaultCultureFieldInfo;
        private static readonly FieldInfo UserDefaultUICultureFieldInfo;

        static LocalizationManager()
        {
            UserDefaultCultureFieldInfo   = GetUserDefaultCultureFieldInfo("s_userDefaultCulture")   ?? GetUserDefaultCultureFieldInfo("m_userDefaultCulture");
            UserDefaultUICultureFieldInfo = GetUserDefaultCultureFieldInfo("s_userDefaultUICulture") ?? GetUserDefaultCultureFieldInfo("m_userDefaultUICulture");

            FieldInfo GetUserDefaultCultureFieldInfo(string n) =>
                typeof(CultureInfo).GetField(n, BindingFlags.Static | BindingFlags.NonPublic);
        }

        // ReSharper disable UnusedMember.Global

        public static CultureInfo ResetUICulture() =>
            SetUICulture(DefaultUICulture);

        public static CultureInfo SetUICulture(int lcid) =>
            SetUICulture(CultureInfo.GetCultureInfo(lcid));

        public static CultureInfo SetUICulture(string name) =>
            SetUICulture(string.IsNullOrEmpty(name) ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(name));

        public static CultureInfo SetUICulture(CultureInfo cultureInfo)
        {
            SetDefaultThreadCurrentCulture(cultureInfo, false);

            CurrentUICulture = cultureInfo;

            UICultureChanged?.Invoke(null, EventArgs.Empty);

            return cultureInfo;
        }

        public static readonly CultureInfo DefaultUICulture = CurrentUICulture;

        public static CultureInfo CurrentUICulture
        {
            get => Thread.CurrentThread.CurrentUICulture;
            private set => Thread.CurrentThread.CurrentUICulture = value;
        }

        private static void SetDefaultThreadCurrentCulture(CultureInfo culture, bool setCulture = true, bool setUICulture = true)
        {
            SetCultureFor(UserDefaultCultureFieldInfo, setCulture);
            SetCultureFor(UserDefaultUICultureFieldInfo, setUICulture);

            void SetCultureFor(FieldInfo fi, bool s)
            {
                if (s && fi != null)
                {
                    fi.SetValue(null, culture);
                }
            }
        }
    }
}
