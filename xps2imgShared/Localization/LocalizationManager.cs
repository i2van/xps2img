using System;
using System.Globalization;

namespace Xps2Img.Shared.Localization
{
    public static class LocalizationManager
    {
        public static event EventHandler UICultureChanged;

        // ReSharper disable UnusedMember.Global

        public static CultureInfo ResetUICulture() =>
            SetUICulture(DefaultUICulture);

        public static CultureInfo SetUICulture(int lcid) =>
            SetUICulture(CultureInfo.GetCultureInfo(lcid));

        public static CultureInfo SetUICulture(string name) =>
            SetUICulture(string.IsNullOrEmpty(name) ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(name));

        public static CultureInfo SetUICulture(CultureInfo cultureInfo)
        {
            // Thread UI culture is async-local: it flows with ExecutionContext and is reverted when a captured
            // context is restored (e.g. after Control.BeginInvoke callback), so set it process-wide instead.
            CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

            UICultureChanged?.Invoke(null, EventArgs.Empty);

            return cultureInfo;
        }

        public static readonly CultureInfo DefaultUICulture = CurrentUICulture;

        public static CultureInfo CurrentUICulture =>
            CultureInfo.CurrentUICulture;
    }
}
