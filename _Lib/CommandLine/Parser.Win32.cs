using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace CommandLine
{
    [SuppressUnmanagedCodeSecurity]
    public static partial class Parser
    {
        // http://www.pinvoke.net/default.aspx/shell32/commandlinetoargvw.html

        // Here's an wrapper to CommandLineToArgvW I found useful (csells@sellsbrothers.com)
        // ReSharper disable once UnusedMember.Global
        public static string[] CommandLineToArgv()
        {
            return CommandLineToArgv(Environment.CommandLine);
        }

        private static string[] CommandLineToArgv(string cmdline)
        {
            if (string.IsNullOrEmpty(cmdline))
            {
                return new string[0];
            }

            var args = new List<string>();
            var argvPtr = IntPtr.Zero;

            try
            {
                argvPtr = CommandLineToArgvW(cmdline, out var argc);

                // argvPtr is a pointer to a pointer; dereference it
                var argPtr = Marshal.ReadIntPtr(argvPtr);

                // CommandLineToArgvW will list the executable as argv[0]
                for (var i = 0; i < argc; i++)
                {
                    var arg = Marshal.PtrToStringUni(argPtr);
                    if (arg == null)
                    {
                        continue;
                    }

                    args.Add(arg);

                    // Increment the pointer address by the number of Unicode bytes
                    // plus one Unicode character for the string's null terminator
                    argPtr += Encoding.Unicode.GetByteCount(arg) + Encoding.Unicode.GetByteCount(new[] { char.MinValue });
                }
            }
            catch
            {
                return args.ToArray();
            }
            finally
            {
                LocalFree(argvPtr);
            }

            return args.ToArray();
        }

        [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
        private static partial IntPtr CommandLineToArgvW(string lpCmdLine, out int pNumArgs);

        [LibraryImport("kernel32.dll")]
        private static partial IntPtr LocalFree(IntPtr hMem);
    }
}
