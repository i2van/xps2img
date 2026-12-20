using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

// ReSharper disable UnusedMember.Global

namespace Xps2Img.Shared.Utils.System
{
    public static class AssemblyInfo
    {
        public static readonly string ApplicationFolder = Path.GetDirectoryName(GetEntryAssembly().Location);

        public static string Title =>
            GetCustomAttribute<AssemblyTitleAttribute>().Title;

        public static string Description =>
            GetCustomAttribute<AssemblyDescriptionAttribute>().Description;

        public static string Company =>
            GetCustomAttribute<AssemblyCompanyAttribute>().Company;

        public static string Product =>
            GetCustomAttribute<AssemblyProductAttribute>().Product;

        public static string Copyright =>
            GetCustomAttribute<AssemblyCopyrightAttribute>().Copyright;

        public static string Trademark =>
            GetCustomAttribute<AssemblyTrademarkAttribute>().Trademark;

        public static string Guid =>
            GetCustomAttribute<GuidAttribute>().Value;

        public static string AssemblyVersion =>
            GetEntryAssembly().GetName().Version.ToString();

        public static string FileVersion =>
            FileVersionInfo.GetVersionInfo(GetEntryAssembly().Location).FileVersion;

        public static string OriginalFilename =>
            VersionInfo.OriginalFilename;

        public static string FileName =>
            VersionInfo.FileName;

        private static T GetCustomAttribute<T>() where T : Attribute =>
            (T)GetEntryAssembly().GetCustomAttributes(typeof(T), false).FirstOrDefault() ??
            (T)Activator.CreateInstance(typeof(T), string.Empty);

        private static FileVersionInfo VersionInfo =>
            FileVersionInfo.GetVersionInfo(GetEntryAssembly().Location);

        private static Assembly GetEntryAssembly() =>
            Assembly.GetEntryAssembly();
    }
}
