using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

using Xps2Img.Shared.Internal;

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
    public async Task GetErrorMessage_HasSeparateDetailsForInternal()
    {
        await AssertMessage(PageException, "17: Failure");
        await AssertMessage(ExitCodeException, "-1: Failure");

        static async Task AssertMessage(Exception ex, string expectedMessage)
        {
            var message = ProcessOutput.RemoveDetails(ConsoleCommandLine.GetErrorMessage(ex, true), out var details);

            await Assert.That(message).IsEqualTo(expectedMessage);
            await Assert.That(details).IsEqualTo(ex.ToString());
        }
    }

    [Test]
    public async Task RemoveDetails_KeepsMessageWithoutDetails()
    {
        await Assert.That(ProcessOutput.RemoveDetails("17: Failure", out var details)).IsEqualTo("17: Failure");
        await Assert.That(details).IsNull();
    }

    private static string GetText(Exception ex) =>
        #if DEBUG
        ex.ToString();
        #else
        ex.Message;
        #endif
}
