//Copyright (c) Microsoft Corporation.  All rights reserved.

using System;
using Microsoft.WindowsAPICodePack.Resources;

namespace MS.WindowsAPICodePack.Internal
{
    /// <summary>
    /// Common Helper methods
    /// </summary>
    public static class CoreHelpers
    {
        /// <summary>
        /// Determines if the application is running on Vista
        /// </summary>
        public static bool RunningOnVista => Environment.OSVersion.Version.Major >= 6;

        /// <summary>
        /// Throws PlatformNotSupportedException if the application is not running on Windows Vista
        /// </summary>
        public static void ThrowIfNotVista()
        {
            if (!RunningOnVista)
            {
                throw new PlatformNotSupportedException(LocalizedMessages.CoreHelpersRunningOnVista);
            }
        }
    }
}
