using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows.Forms;

// ReSharper disable IdentifierTypo
// ReSharper disable UnusedMember.Global
// ReSharper disable CommentTypo
// ReSharper disable InconsistentNaming

namespace Xps2ImgUI.Utils.UI;

[SuppressUnmanagedCodeSecurity]
internal static partial class Win32Utils
{
    public static class Messages
    {
        public const uint WM_APP = 0x8000U;
        public const uint WM_NCLBUTTONDBLCLK = 0x00A3;
        public const uint WM_LBUTTONDOWN = 0x0201;
        public const uint WM_LBUTTONDBLCLK = 0x0203;
        public const uint WM_CONTEXTMENU = 0x007B;
        public const uint WM_KEYDOWN = 0x0100;
        public const uint WM_SYSCOMMAND = 0x0112;
        public const uint WM_INITMENUPOPUP = 0x0117;
    }

    public static class Consts
    {
        public const uint HTCAPTION = 2;
        public const int SC_RESTORE = 0xF120;
    }

    public static class Keys
    {
        public const int VK_DELETE = 0x2E;
        public const int VK_SPACE = 0x20;
        public const int VK_UP = 0x26;
        public const int VK_DOWN = 0x28;
        public const int VK_F4 = 0x73;
    }

    extension(IntPtr intPtr)
    {
        public Point GetPoint() =>
            new Point(intPtr.GetInt());

        public int GetInt() =>
            IntPtr.Size == 8 ? unchecked((int)intPtr.ToInt64()) : intPtr.ToInt32();
    }

    extension(Form form)
    {
        public void Restore()
        {
            if (!form.IsDisposed)
            {
                ShowWindow(form.Handle, SW_RESTORE);
            }
        }

        public bool IsForegroundWindow()
        {
            if (form.IsDisposed)
            {
                return false;
            }

            return form.MdiChildren.Select(f => f.Handle)
                    .Union(form.OwnedForms.Select(f => f.Handle)
                    .Union(new[] { form.Handle }))
                    .Contains(GetForegroundWindow());
        }

        // http://pietschsoft.com/post/2009/01/26/CSharp-Flash-Window-in-Taskbar-via-Win32-FlashWindowEx.aspx
        public void Flash() =>
            Flash(form, FLASHW_ALL | FLASHW_TIMERNOFG, uint.MaxValue);

        public void Flash(uint count) =>
            Flash(form, FLASHW_ALL, count);

        private void Flash(uint flags, uint timeout)
        {
            if (form.IsDisposed)
            {
                return;
            }

            var fi = Create_FLASHWINFO(form.Handle, flags, timeout, 0);
            FlashWindowEx(ref fi);
        }

        public void StartFlashing() =>
            Flash(form, uint.MaxValue);

        public void StopFlashing() =>
            Flash(form, FLASHW_STOP, uint.MaxValue);

        public void RemoveSystemMenuDisabledItems(bool keepRestore = false)
        {
            if (form.IsDisposed)
            {
                return;
            }

            var hMenu = GetSystemMenu(form.Handle, false);
            if (hMenu == IntPtr.Zero)
            {
                return;
            }

            var menuItemInfo =  new MENUITEMINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(MENUITEMINFO)),
                fMask = MIIM_STATE | MIIM_ID | MIIM_FTYPE
            };

            for (var itemPosition = 0; itemPosition < GetMenuItemCount(hMenu);)
            {
                if (GetMenuItemInfo(hMenu, (uint)itemPosition, true, ref menuItemInfo) &&
                    (menuItemInfo.fState & MFS_DISABLED) != 0 &&
                    (menuItemInfo.fType & MFT_SEPARATOR) == 0 &&
                    !(keepRestore && menuItemInfo.wID == Consts.SC_RESTORE))
                {
                    RemoveMenu(hMenu, (uint)itemPosition, MF_BYPOSITION);
                    continue;
                }
                itemPosition++;
            }

            // Only Move, separator and Close are left.
            if (GetMenuItemCount(hMenu) == 3 &&
                GetMenuItemInfo(hMenu, 1, true, ref menuItemInfo) &&
                (menuItemInfo.fType & MFT_SEPARATOR) != 0)
            {
                RemoveMenu(hMenu, 1, MF_BYPOSITION);
            }
        }

        public void EnableSysClose(bool enable) =>
            EnableMenuItem(GetSystemMenu(form.Handle, false), SC_CLOSE, enable ? MF_ENABLED : MF_GRAYED);

        public void EnableSysRestore() =>
            EnableMenuItem(GetSystemMenu(form.Handle, false), Consts.SC_RESTORE, MF_ENABLED);
    }

    /// <summary>
    /// Stop flashing. The system restores the window to its original state.
    /// </summary>
    private const uint FLASHW_STOP = 0;

    /// <summary>
    /// Flash the window caption.
    /// </summary>
    private const uint FLASHW_CAPTION = 0x00000001;

    /// <summary>
    /// Flash the taskbar button.
    /// </summary>
    private const uint FLASHW_TRAY = 0x00000002;

    /// <summary>
    /// Flash both the window caption and taskbar button.
    /// This is equivalent to setting the FLASHW_CAPTION | FLASHW_TRAY flags.
    /// </summary>
    private const uint FLASHW_ALL = FLASHW_CAPTION | FLASHW_TRAY;

    /// <summary>
    /// Flash continuously, until the FLASHW_STOP flag is set.
    /// </summary>
    // ReSharper disable once UnusedMember.Local
    private const uint FLASHW_TIMER = 0x00000004;

    /// <summary>
    /// Flash continuously until the window comes to the foreground.
    /// </summary>
    private const uint FLASHW_TIMERNOFG = 0x0000000C;

    [StructLayout(LayoutKind.Sequential)]
    private struct FLASHWINFO
    {
        /// <summary>
        /// The size of the structure in bytes.
        /// </summary>
        public uint cbSize;
        /// <summary>
        /// A Handle to the Window to be Flashed. The window can be either opened or minimized.
        /// </summary>
        public IntPtr hwnd;
        /// <summary>
        /// The Flash Status.
        /// </summary>
        public uint dwFlags;
        /// <summary>
        /// The number of times to Flash the window.
        /// </summary>
        public uint uCount;
        /// <summary>
        /// The rate at which the Window is to be flashed, in milliseconds. If Zero, the function uses the default cursor blink rate.
        /// </summary>
        public uint dwTimeout;
    }

    private static FLASHWINFO Create_FLASHWINFO(IntPtr handle, uint flags, uint count, uint timeout)
    {
        var fi = new FLASHWINFO();
        fi.cbSize = Convert.ToUInt32(Marshal.SizeOf(fi));
        fi.hwnd = handle;
        fi.dwFlags = flags;
        fi.uCount = count;
        fi.dwTimeout = timeout;
        return fi;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FlashWindowEx(ref FLASHWINFO pwfi);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(IntPtr hIcon);

    private const uint SW_RESTORE = 0x09;

    [LibraryImport("user32.dll")]
    private static partial int ShowWindow(IntPtr hWnd, uint msg);

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetForegroundWindow();

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetSystemMenu(IntPtr hWnd, [MarshalAs(UnmanagedType.Bool)] bool bRevert);

    private const uint MF_BYPOSITION = 0x00000400;
    private const uint MF_ENABLED    = 0x00000000;
    private const uint MF_GRAYED     = 0x00000001;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RemoveMenu(IntPtr hMenu, uint uPosition, uint uFlags);

    [LibraryImport("user32.dll")]
    private static partial int GetMenuItemCount(IntPtr hMenu);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMenuItemInfo(IntPtr hMenu, uint uItem, bool fByPosition, ref MENUITEMINFO lpmii);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private const int SC_CLOSE = 0xF060;

    [LibraryImport("user32.dll")]
    private static partial int EnableMenuItem(IntPtr hMenu, int wIDEnableItem, uint wEnable);

    private const uint MIIM_STATE    = 0x00000001;
    private const uint MIIM_ID       = 0x00000002;
    private const uint MIIM_FTYPE    = 0x00000100;

    private const uint MFS_DISABLED  = 0x00000003;
    private const uint MFT_SEPARATOR = 0x00000800;

    // ReSharper disable MemberCanBePrivate.Local
    // ReSharper disable FieldCanBeMadeReadOnly.Local
    [StructLayout(LayoutKind.Sequential)]
    private struct MENUITEMINFO
    {
        public uint cbSize;
        public uint fMask;
        public uint fType;
        public uint fState;
        public uint wID;
        public IntPtr hSubMenu;
        public IntPtr hbmpChecked;
        public IntPtr hbmpUnchecked;
        public IntPtr dwItemData;
        public string dwTypeData;
        public uint cch;
        public IntPtr hbmpItem;
    }

    private const uint ATTACH_PARENT_PROCESS = 0x0ffffffff;

    // ReSharper restore MemberCanBePrivate.Local
    // ReSharper restore FieldCanBeMadeReadOnly.Local

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint dwProcessId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool FreeConsole();

    public static bool AttachConsole() =>
        AttachConsole(ATTACH_PARENT_PROCESS);

    extension(IntPtr handle)
    {
        public void PostMessage(uint msg, object data)
        {
            var gcHandle = GCHandle.Alloc(data);

            // Released by GetPostMessageData otherwise.
            if (!PostMessage(handle, msg, IntPtr.Zero, GCHandle.ToIntPtr(gcHandle)))
            {
                gcHandle.Free();
            }
        }
    }

    extension(Message msg)
    {
        public T GetPostMessageData<T>()
        {
            var gcHandle = GCHandle.FromIntPtr(msg.LParam);
            var data = (T)gcHandle.Target!;
            gcHandle.Free();
            return data;
        }
    }
}
