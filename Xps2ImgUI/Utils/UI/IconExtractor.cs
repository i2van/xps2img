using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security;
using System.Runtime.InteropServices;

// ReSharper disable IdentifierTypo
// ReSharper disable CommentTypo
// ReSharper disable CheckNamespace

// http://www.codeproject.com/KB/cs/IconExtractor.aspx

namespace TKageyu.Utils
{
    [SuppressUnmanagedCodeSecurity]
    public partial class IconExtractor : IDisposable
    {
        #region Win32 interop.

        #region Unmanaged Types

        [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Auto)]
        private delegate bool EnumResNameProc(IntPtr hModule, int lpszType, IntPtr lpszName, IconResInfo lParam);

        #endregion

        #region Consts.

        private const int LOAD_LIBRARY_AS_DATAFILE = 0x00000002;

        private const int RT_ICON = 3;
        private const int RT_GROUP_ICON = 14;

        private const int ERROR_SUCCESS = 0;
        private const int ERROR_FILE_NOT_FOUND = 2;
        private const int ERROR_BAD_EXE_FORMAT = 193;

        private const int SIZEOF_ICONDIR = 6;            // sizeof(ICONDIR) 
        private const int SIZEOF_ICONDIRENTRY = 16;      // sizeof(ICONDIRENTRY)
        private const int SIZEOF_GRPICONDIRENTRY = 14;   // sizeof(GRPICONDIRENTRY)

        #endregion

        #region API Functions

        [LibraryImport("kernel32.dll", EntryPoint = "LoadLibraryExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        private static partial IntPtr LoadLibraryEx(string lpFileName, IntPtr hFile, int dwFlags);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool FreeLibrary(IntPtr hModule);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool EnumResourceNames(IntPtr hModule, int lpszType, EnumResNameProc lpEnumFunc, IconResInfo lParam);

        [LibraryImport("kernel32.dll", EntryPoint = "FindResourceW", SetLastError = true)]
        private static partial IntPtr FindResource(IntPtr hModule, IntPtr lpName, int lpType);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        private static partial IntPtr LoadResource(IntPtr hModule, IntPtr hResInfo);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        private static partial IntPtr LockResource(IntPtr hResData);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        private static partial int SizeofResource(IntPtr hModule, IntPtr hResInfo);

        #endregion
        #endregion

        #region Managed Types
        
        private class IconResInfo
        {
            public readonly List<ResourceName> IconNames = new List<ResourceName>();
        }

        private class ResourceName
        {
            private IntPtr Id { get; }
            private string Name { get; }

            private IntPtr _bufPtr = IntPtr.Zero;

            public ResourceName(IntPtr lpName)
            {
                if ((uint)lpName >> 16 == 0) // #define IS_INTRESOURCE(_r) ((((ULONG_PTR)(_r)) >> 16) == 0)
                {
                    Id = lpName;
                    Name = null;
                }
                else
                {
                    Id = IntPtr.Zero;
                    Name = Marshal.PtrToStringAuto(lpName);
                }
            }

            public IntPtr GetValue()
            {
                if (Name == null)
                {
                    return Id;
                }
                _bufPtr = Marshal.StringToHGlobalAuto(Name);
                return _bufPtr;
            }

            public void Free()
            {
                if (_bufPtr != IntPtr.Zero)
                {
                     Marshal.FreeHGlobal(_bufPtr);
                    _bufPtr = IntPtr.Zero;
                }
            }
        }

        #endregion

        #region Private Fields

        private IntPtr _hModule;
        private readonly IconResInfo _resInfo;

        private Icon[] _iconCache;

        #endregion

        #region Public Properties

        // Full path 
        public string FileName { get; }

        public int IconCount => _resInfo.IconNames.Count;

        #endregion

        #region Contructor/Destructor and relatives

        /// <summary>
        /// Load the specified executable file or DLL, and get ready to extract the icons.
        /// </summary>
        /// <param name="filename">The name of a file from which icons will be extracted.</param>
        public IconExtractor(string filename)
        {
            if (filename == null)
            {
                throw new ArgumentNullException(nameof(filename));
            }

            int lastError;

            _hModule = LoadLibraryEx(filename, IntPtr.Zero, LOAD_LIBRARY_AS_DATAFILE);
            if (_hModule == IntPtr.Zero)
            {
                lastError = Marshal.GetLastWin32Error();
                switch (lastError)
                {
                    case ERROR_FILE_NOT_FOUND:
                        throw new FileNotFoundException($"Specified file '{filename}' is not found.");

                    case ERROR_BAD_EXE_FORMAT:
                        throw new ArgumentException($"Specified file '{filename}' is not an executable file or DLL.");

                    default:
                        throw new Win32Exception(lastError);
                }
            }

            lastError = Marshal.GetLastWin32Error();
            if (lastError != ERROR_SUCCESS)
            {
                    throw new Win32Exception(lastError);
            }

            FileName = filename;

            _resInfo = new IconResInfo();
            var success = EnumResourceNames(_hModule, RT_GROUP_ICON, EnumResNameCallBack, _resInfo);
            if (!success)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            _iconCache = new Icon[ IconCount ];
        }

        ~IconExtractor()
        {
#if DEBUG
            System.Diagnostics.Debug.Fail("DO NOT RELY ON FINALIZER! Use using(new IconExtractor(...)) instead!");
#else
            Dispose();
#endif
        }

        public void Dispose()
        {
            if (_hModule != IntPtr.Zero)
            {
                FreeLibrary(_hModule);
                _hModule = IntPtr.Zero;
            }

            if (_iconCache != null)
            {
                foreach (var i in _iconCache)
                {
                    i?.Dispose();
                }

                _iconCache = null;
            }

            GC.SuppressFinalize(this);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Extract an icon from the loaded executable file or DLL. 
        /// </summary>
        /// <param name="iconIndex">The zero-based index of the icon to be extracted.</param>
        /// <returns>A System.Drawing.Icon object which may consists of multiple icons.</returns>
        /// <remarks>Always returns new copy of the Icon. It should be disposed by the user.</remarks>
        public Icon GetIcon(int iconIndex)
        {
            if (_hModule == IntPtr.Zero)
            {
                throw new ObjectDisposedException("IconExtractor");
            }

            if (iconIndex < 0 || IconCount <= iconIndex)
            {
                throw new ArgumentException(
                    "iconIndex is out of range. It should be between 0 and " + (IconCount - 1).ToString(CultureInfo.InvariantCulture) + ".");
            }

            if (_iconCache[ iconIndex ] == null)
            {
                _iconCache[ iconIndex ] = CreateIcon(iconIndex);
            }

            return (Icon)_iconCache[ iconIndex ].Clone();
        }

        /// <summary>
        /// Split an Icon consists of multiple icons into an array of Icon each consist of single icons.
        /// </summary>
        /// <param name="icon">The System.Drawing.Icon to be split.</param>
        /// <returns>An array of System.Drawing.Icon each consist of single icons.</returns>
        public static Icon[] SplitIcon(Icon icon)
        {
            if (icon == null)
            {
                throw new ArgumentNullException(nameof(icon));
            }

            // Get multiple .ico file image.
            byte[] srcBuf;
            using (var stream = new MemoryStream())
            {
                icon.Save(stream);
                srcBuf = stream.ToArray();
            }

            var splitIcons = new List<Icon>();
            {
                int count = BitConverter.ToInt16(srcBuf, 4); // ICONDIR.idCount

                for (var i = 0; i < count; i++)
                {
                    using (var destStream = new MemoryStream())
                    using (var writer = new BinaryWriter(destStream))
                    {
                        // Copy ICONDIR and ICONDIRENTRY.
                        writer.Write(srcBuf, 0, SIZEOF_ICONDIR - 2);
                        writer.Write((short)1);    // ICONDIR.idCount == 1;

                        writer.Write(srcBuf, SIZEOF_ICONDIR + SIZEOF_ICONDIRENTRY * i, SIZEOF_ICONDIRENTRY - 4);
                        writer.Write(SIZEOF_ICONDIR + SIZEOF_ICONDIRENTRY);    // ICONDIRENTRY.dwImageOffset = sizeof(ICONDIR) + sizeof(ICONDIRENTRY)

                        // Copy picture and mask data.
                        var imgSize = BitConverter.ToInt32(srcBuf, SIZEOF_ICONDIR + SIZEOF_ICONDIRENTRY * i + 8);       // ICONDIRENTRY.dwBytesInRes
                        var imgOffset = BitConverter.ToInt32(srcBuf, SIZEOF_ICONDIR + SIZEOF_ICONDIRENTRY * i + 12);    // ICONDIRENTRY.dwImageOffset
                        writer.Write(srcBuf, imgOffset, imgSize);

                        // Create new icon.
                        destStream.Seek(0, SeekOrigin.Begin);
                        splitIcons.Add(new Icon(destStream));
                    }
                }
            }

            return splitIcons.ToArray();
        }

        public override string ToString()
        {
            var text = $"IconExtractor (Filename: '{FileName}', IconCount: {IconCount})";
            return text;
        }

        #endregion

        #region Private Methods

        private static bool EnumResNameCallBack(IntPtr hModule, int lpszType, IntPtr lpszName, IconResInfo lParam)
        {
            // Callback function for EnumResourceNames().

            if (lpszType == RT_GROUP_ICON)
            {
                lParam.IconNames.Add(new ResourceName(lpszName));
            }

            return true;
        }

        private Icon CreateIcon(int iconIndex)
        {
            // Get group icon resource.
            var srcBuf = GetResourceData(_hModule, _resInfo.IconNames[ iconIndex ], RT_GROUP_ICON);

            // Convert the resouce into an .ico file image.
            using (var destStream = new MemoryStream())
            using (var writer = new BinaryWriter(destStream))
            {
                int count = BitConverter.ToUInt16(srcBuf, 4); // ICONDIR.idCount
                var imgOffset = SIZEOF_ICONDIR + SIZEOF_ICONDIRENTRY * count;

                // Copy ICONDIR.
                writer.Write(srcBuf, 0, SIZEOF_ICONDIR);

                for (var i = 0; i < count; i++)
                {
                    // Copy GRPICONDIRENTRY converting into ICONDIRENTRY.
                    writer.BaseStream.Seek(SIZEOF_ICONDIR + SIZEOF_ICONDIRENTRY * i, SeekOrigin.Begin);
                    writer.Write(srcBuf, SIZEOF_ICONDIR + SIZEOF_GRPICONDIRENTRY * i, SIZEOF_ICONDIRENTRY - 4);   // Common fields of structures
                    writer.Write(imgOffset);                                                    // ICONDIRENTRY.dwImageOffset

                    // Get picture and mask data, then copy them.
                    var nID = (IntPtr)BitConverter.ToUInt16(srcBuf, SIZEOF_ICONDIR + SIZEOF_GRPICONDIRENTRY * i + 12); // GRPICONDIRENTRY.nID
                    var imgBuf = GetResourceData(_hModule, nID, RT_ICON);

                    writer.BaseStream.Seek(imgOffset, SeekOrigin.Begin);
                    writer.Write(imgBuf, 0, imgBuf.Length);

                    imgOffset += imgBuf.Length;
                }

                destStream.Seek(0, SeekOrigin.Begin);
                return new Icon(destStream);
            }
        }

        private static byte[] GetResourceData(IntPtr hModule, IntPtr lpName, int lpType)
        {
            // Get binary image of the specified resource.

            var hResInfo = FindResource(hModule, lpName, lpType);
            if (hResInfo == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            var hResData = LoadResource(hModule, hResInfo);
            if (hResData == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            var hGlobal = LockResource(hResData);
            if (hGlobal == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            var resSize = SizeofResource(hModule, hResInfo);
            if (resSize == 0)
            {
                throw new Win32Exception();
            }

            var buf = new byte[ resSize ];
            Marshal.Copy(hGlobal, buf, 0, buf.Length);

            return buf;
        }

        private static byte[] GetResourceData(IntPtr hModule, ResourceName name, int lpType)
        {
            try
            {
                var lpName = name.GetValue();
                return GetResourceData(hModule, lpName, lpType);
            }
            finally
            {
                name.Free();
            }
        }

        #endregion
    }
}
