using System.Runtime.InteropServices;

namespace Xps2Img.Utils;

// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Local
internal static partial class Win32
{
    // Declare the SetConsoleCtrlHandler function
    // as external and receiving a delegate. 
    [DllImport("Kernel32")]
    public static extern bool SetConsoleCtrlHandler(HandlerRoutine HandlerRoutine, bool Add);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetConsoleCP(int codePageId);

    // A delegate type to be used as the handler routine 
    // for SetConsoleCtrlHandler.
    public delegate bool HandlerRoutine(CtrlTypes CtrlType);

    // An enumerated type for the control messages
    // sent to the handler routine.
    // ReSharper disable UnusedMember.Global
    public enum CtrlTypes
    {
        CTRL_C_EVENT        = 0,
        CTRL_BREAK_EVENT    = 1,
        CTRL_CLOSE_EVENT    = 2,
        CTRL_LOGOFF_EVENT   = 5,
        CTRL_SHUTDOWN_EVENT = 6
    }
    // ReSharper restore UnusedMember.Global
}
