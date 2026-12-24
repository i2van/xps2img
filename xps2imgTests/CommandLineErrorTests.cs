using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

using Xps2ImgLib;

using ConsoleCommandLine = Xps2Img.CommandLine.CommandLine;
using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2ImgTests;

public sealed class CommandLineErrorTests
{
    private static readonly Exception PageException     = new ConversionFailedException("Failure", 17, new InvalidDataException());
    private static readonly Exception ExitCodeException = new ConversionFailedException("Failure", ReturnCode.InvalidPages);

    [Test]
    [Arguments("en-US", "Error: Page 17: ", "Error: ")]
    [Arguments("uk-UA", "Помилка: Сторінка 17: ", "Помилка: ")]
    public async Task GetErrorMessage_HasPageOfFailedPageOnly(string culture, string pageHeader, string header)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

        // Debug build displays exception type.
        await Assert.That(ConsoleCommandLine.GetErrorMessage(PageException, false)).StartsWith(pageHeader + GetText(PageException));
        await Assert.That(ConsoleCommandLine.GetErrorMessage(ExitCodeException, false)).StartsWith(header + GetText(ExitCodeException));
    }

    [Test]
    public async Task GetErrorMessage_IsNotChangedForInternal()
    {
        await Assert.That(ConsoleCommandLine.GetErrorMessage(PageException, true)).StartsWith("17: " + GetText(PageException));
        await Assert.That(ConsoleCommandLine.GetErrorMessage(ExitCodeException, true)).StartsWith("-1: " + GetText(ExitCodeException));
    }

    private static string GetText(Exception ex) =>
        #if DEBUG
        ex.ToString();
        #else
        ex.Message;
        #endif
}
