using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

using Xps2Img.Shared.Internal;
using Xps2Img.Shared.Utils;

using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2ImgUI.Model;

internal partial class Xps2ImgModel
{
    [GeneratedRegex(@"^\[\s*(?<percent>\d+)%\].+?\s*[^\d]+(?<page>\d+)\s+\(\s*(?<pages>\d+/\d+)\).+?'(?<file>.+)'")]
    private static partial Regex OutputRegex();

    [GeneratedRegex(@"^(?<page>[^:]+):\s+(?<message>[\s\S]+)$")]
    private static partial Regex ErrorMessageRegex();

    private void OutputDataReceivedHandler(object? sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.Data))
        {
            return;
        }

        var args = GetConversionProgressEventArgs(e.Data);
        if (args is null)
        {
            return;
        }

        RegisterLastProcessedPage(sender, args.Page);

        IsProgressStarted = true;

        OutputDataReceived?.Invoke(this, args);
    }

    private void RegisterLastProcessedPage(object? sender, int page)
    {
        if (!CanResume)
        {
            return;
        }

        var lastConvertedPage = _processLastConvertedPage.First(p => ReferenceEquals(p.Process, sender));
        if (lastConvertedPage.Page != 0)
        {
            _processedIntervals.Set(lastConvertedPage.Page, false);
        }

        lastConvertedPage.Page = page;
    }

    private ConversionProgressEventArgs? GetConversionProgressEventArgs(string data)
    {
        var match = OutputRegex().Match(data);
        if (!match.Success)
        {
            return null;
        }

        var pageIndex = _pagesProcessedDelta + Interlocked.Increment(ref _pagesProcessed);
        var percent = pageIndex*100.0 / PagesTotal;
        var pages = string.Format(Resources.Strings.PageOfPagesFormat, pageIndex, PagesTotal);
        var page = int.Parse(GetMatchedValue(match, "page", "0"), CultureInfo.InvariantCulture);
        var file = GetMatchedValue(match, "file", string.Empty);

        return new ConversionProgressEventArgs(percent, page, pages, file);
    }

    private void ErrorDataReceivedHandler(object? sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.Data))
        {
            return;
        }

        ProcessOutput.TryDecode(e.Data, out var errorMessage);

        var args = GetConversionErrorEventArgs(errorMessage);

        if (FailedPageNumberRegistered(args))
        {
            return;
        }

        // Ignored page errors are not reported, so they should not hide this one.
        var isErrorReported = InterlockedUtils.GetAndSet(ref _isErrorReported, true);

        // Errors are never ignored on clean.
        if (!IgnoreErrors || IsDeleteMode)
        {
            // Process has not exited yet, but closing application from now on is not a cancellation.
            SetErrorExitCode(ReturnCode.Failed);
            Stop();
        }

        if (!isErrorReported)
        {
            ErrorDataReceived?.Invoke(this, args);
        }
    }

    private bool FailedPageNumberRegistered(ConversionErrorEventArgs args)
    {
        if (!IgnoreErrors || args is not { Page: { } page })
        {
            return false;
        }

        lock (_errorPages.SyncRoot)
        {
            _errorPages.Set(page, true);
        }

        return true;
    }

    private static ConversionErrorEventArgs GetConversionErrorEventArgs(string errorMessage)
    {
        errorMessage = ProcessOutput.RemoveDetails(errorMessage, out var details);

        var match = ErrorMessageRegex().Match(errorMessage);
        return new ConversionErrorEventArgs(GetMatchedValue(match, "message", errorMessage), details, GetMatchedValue(match, "page"));
    }

    [return: NotNullIfNotNull(nameof(defaultValue))]
    private static string? GetMatchedValue(Match match, string groupName, string? defaultValue = null) =>
        match.Success ? match.Groups[groupName].Value : defaultValue;

    private void ExitedHandler(object? sender, EventArgs e)
    {
        var process = (Process) sender!;

        process.Exited -= ExitedHandler;

        try
        {
            // Wait until redirected output is processed, otherwise last progress and errors might be lost.
            process.WaitForExit();

            if (process.ExitCode != ExitOK)
            {
                // Process launched internally might return failed page number, which is not a valid exit code.
                SetErrorExitCode(ReturnCode.Failed);
            }

            FreeProcessResources(process);
        }
        // ReSharper disable once CatchAllClause
        catch
        {
            // ignored
        }
        finally
        {
            Interlocked.Decrement(ref _threadsLeft);
        }
    }
}
