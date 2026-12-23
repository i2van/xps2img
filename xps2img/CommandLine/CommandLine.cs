using System;
using System.Globalization;
using System.IO;
using System.Windows.Markup;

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

    public static int DisplayError(Exception ex, bool launchedAsInternal)
    {
        if (ex is ConversionCancelledException)
        {
            return ReturnCode.UserCancelled;
        }

        var exceptionHint = GetExceptionHint(ex);

        var conversionException = ex as ConversionFailedException;

        var page = launchedAsInternal && conversionException is { InnerException: XamlParseException }
                    ? conversionException.Page
                    : -1;

        var exceptionMessage = ex
                                #if DEBUG
                                .ToString();
                                #else
                                .Message;
                                #endif

        var hintFormat = string.IsNullOrWhiteSpace(exceptionHint)
                           ? string.Empty
                           : string.Format((launchedAsInternal ? "{0}{0}" : "\x20") + "{{2}}", Environment.NewLine);

        var message = string.Format("{0}: {1}" + hintFormat,
                                    launchedAsInternal
                                        ? page.ToString(CultureInfo.InvariantCulture)
                                        : Resources.Strings.Error_Header,
                                    exceptionMessage,
                                    exceptionHint);

        Console.Error.WriteLine(ProcessOutput.Encode(message, launchedAsInternal));

        // Exception of the failed page always has inner one, otherwise page is an exit code.
        if (conversionException is { InnerException: null, Page: ReturnCode.InvalidPages })
        {
            return ReturnCode.InvalidPages;
        }

        return !launchedAsInternal || conversionException is null
                ? ReturnCode.Failed
                : page != -1
                    ? page
                    : conversionException.Page;
    }

    #endregion
}
