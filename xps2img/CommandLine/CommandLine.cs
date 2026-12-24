using System;
using System.Globalization;
using System.IO;

using CommandLine;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Internal;
using Xps2Img.Shared.Utils.System;

using Xps2ImgLib;

using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2Img.CommandLine;

internal static class CommandLine
{
    #region Methods.

    public static Options? Parse(string[] args) =>
        Parser.Parse<Options>(args);

    public static bool IsUsageDisplayed<T>(string[] args)
    {
        if (!Parser.IsUsageRequested(args))
        {
            return false;
        }

        // ReSharper disable once LocalizableElement
        Console.WriteLine("{1} {2}{0}{0}{3}",
                          Environment.NewLine,
                          AssemblyInfo.Description.TrimEnd('.'),
                          AssemblyInfo.AssemblyVersion,
                          Parser.GetUsageString<T>());

        return true;
    }

    private static string? GetExceptionHint<T>(Exception ex, string message) where T: Exception =>
        ex is T || ex.InnerException is T ? message : null;

    private static string GetExceptionHint(Exception ex) =>
        GetExceptionHint<IOException>(ex, Resources.Strings.Message_DiskStorage) ??
        GetExceptionHint<UnauthorizedAccessException>(ex, Resources.Strings.Message_FileAccess) ??
        GetExceptionHint<OutOfMemoryException>(ex, Resources.Strings.Message_Memory) ??
        string.Empty;

    // Exception of the failed page always has inner one, otherwise page is an exit code.
    private static int GetPage(Exception ex) =>
        ex is ConversionFailedException { InnerException: not null } conversionException
            ? conversionException.Page
            : -1;

    private static string GetErrorHeader(int page, bool launchedAsInternal)
    {
        if (launchedAsInternal)
        {
            return page.ToString(CultureInfo.InvariantCulture);
        }

        return page == -1
                ? Resources.Strings.Error_Header
                : $"{Resources.Strings.Error_Header}: {string.Format(Resources.Strings.Error_PageHeader, page)}";
    }

    internal static string GetErrorMessage(Exception ex, bool launchedAsInternal)
    {
        var exceptionHint = GetExceptionHint(ex);

        #if DEBUG
        var exceptionMessage = launchedAsInternal ? ex.Message : ex.ToString();
        #else
        var exceptionMessage = ex.Message;
        #endif

        var hintFormat = string.IsNullOrWhiteSpace(exceptionHint)
                           ? string.Empty
                           : string.Format((launchedAsInternal ? "{0}{0}" : "\x20") + "{{2}}", Environment.NewLine);

        var errorMessage = string.Format("{0}: {1}" + hintFormat,
                                         GetErrorHeader(GetPage(ex), launchedAsInternal),
                                         exceptionMessage,
                                         exceptionHint);

        return launchedAsInternal
                ? ProcessOutput.AppendDetails(errorMessage, ex.ToString())
                : errorMessage;
    }

    public static int DisplayError(Exception ex, bool launchedAsInternal)
    {
        if (ex is ConversionCancelledException)
        {
            return ReturnCode.UserCancelled;
        }

        Console.Error.WriteLine(ProcessOutput.Encode(GetErrorMessage(ex, launchedAsInternal), launchedAsInternal));

        var conversionException = ex as ConversionFailedException;

        if (conversionException is { InnerException: null, Page: ReturnCode.InvalidPages })
        {
            return ReturnCode.InvalidPages;
        }

        return !launchedAsInternal || conversionException is null
                ? ReturnCode.Failed
                : conversionException.Page;
    }

    #endregion
}
