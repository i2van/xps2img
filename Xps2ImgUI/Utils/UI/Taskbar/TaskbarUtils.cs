using System;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows.Forms;

using Xps2ImgUI.Utils.UI.Taskbar.Interop;

// ReSharper disable UnusedMember.Global
// ReSharper disable IdentifierTypo
// ReSharper disable StringLiteralTypo
// ReSharper disable InconsistentNaming

namespace Xps2ImgUI.Utils.UI.Taskbar;

[SuppressUnmanagedCodeSecurity]
internal static partial class TaskbarUtils
{
    #region Infrastructure

    public static ITaskbarList3 TaskbarList
    {
        get
        {
            if (_taskbarList is null)
            {
                lock (_taskbarListLock)
                {
                    if (_taskbarList is null)
                    {
                        // ReSharper disable once SuspiciousTypeConversion.Global
                        var taskbarList = new TaskbarList() as ITaskbarList3;
                        var supported = taskbarList is not null;

                        taskbarList = taskbarList ?? new TaskbarListStub();
                        taskbarList.HrInit();

                        _taskbarList = taskbarList;
                        _supported = supported;
                    }
                }
            }
            return _taskbarList;
        }
    }

    public static uint WM_TaskbarButtonCreated
    {
        get
        {
            if (_uTBBCMsg == 0)
            {
                _uTBBCMsg = RegisterWindowMessage("TaskbarButtonCreated");

                ChangeWindowMessageFilter(_uTBBCMsg, MSGFLT_ADD);
                ChangeWindowMessageFilter(WM_COMMAND, MSGFLT_ADD);
            }
            return _uTBBCMsg;
        }
    }

    private static volatile bool _supported;

    public static bool Supported => _supported;

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessage(string lpString);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ChangeWindowMessageFilter(uint message, uint dwFlag);

    private const uint MSGFLT_ADD = 1;
    private const int  WM_COMMAND = 0x111;

    private static readonly Lock _taskbarListLock = new();
    private static volatile uint _uTBBCMsg;

    private static volatile ITaskbarList3? _taskbarList;

    #endregion

    #region Taskbar Progress Bar

    private static void SetProgressState(IntPtr hwnd, TaskbarProgressState state) =>
        TaskbarList.SetProgressState(hwnd, (TBPFLAG)state);

    extension(Form form)
    {
        public void SetProgressState(TaskbarProgressState state)
        {
            if (form.IsDisposed)
            {
                return;
            }

            SetProgressState(form.Handle, state);
        }
    }

    private static void SetProgressValue(IntPtr hwnd, int current, int maximum) =>
        TaskbarList.SetProgressValue(hwnd, (ulong)current, (ulong)maximum);

    extension(Form form)
    {
        public void SetProgressValue(int current, int maximum)
        {
            if (form.IsDisposed)
            {
                return;
            }

            SetProgressValue(form.Handle, current, maximum);
        }
    }

    #endregion
}
