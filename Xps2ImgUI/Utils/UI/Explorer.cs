using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

using Xps2Img.Shared.Utils;

namespace Xps2ImgUI.Utils.UI;

internal static partial class Explorer
{
    public static void Browse(string pathOrFile)
    {
        PathUtils.TryGetAbsolutePath(pathOrFile, out pathOrFile);
        SelectInOpened(pathOrFile);
    }

    // Trailing separator prevents the executable with the same name from being run.
    public static void OpenFolder(string folder) =>
        ShellExecute(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar);

    public static void ShellExecute(string command, bool useShellExecute = true, string? arguments = null, string? verb = null)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = command,
            UseShellExecute = useShellExecute || !string.IsNullOrWhiteSpace(verb),
            Verb = verb,
            Arguments = arguments ?? string.Empty
        });
    }

    // ReSharper disable IdentifierTypo
    [DllImport("shell32.dll")]
    private static extern int SHOpenFolderAndSelectItems(IntPtr pidlFolder, uint cidl, [MarshalAs(UnmanagedType.LPArray)] IntPtr[] apidl, uint dwFlags);

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial void SHParseDisplayName(string? name, IntPtr bindingContext, out IntPtr pidl, uint sfgaoIn, out uint psfgaoOut);
    // ReSharper restore IdentifierTypo

    private static void SelectInOpened(string filePath)
    {
        var folderPath = Path.GetDirectoryName(filePath);

        SHParseDisplayName(folderPath, IntPtr.Zero, out var folder, 0, out _);

        if (folder == IntPtr.Zero)
        {
            return;
        }

        SHParseDisplayName(filePath, IntPtr.Zero, out var file, 0, out _);

        if (file != IntPtr.Zero)
        {
            IntPtr[] files = { file };

            SHOpenFolderAndSelectItems(folder, (uint)files.Length, files, 0);
            Marshal.FreeCoTaskMem(file);
        }

        Marshal.FreeCoTaskMem(folder);
    }
}
