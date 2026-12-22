using System.Threading.Tasks;

using CommandLine;

using Xps2Img.Shared.CommandLine;

using Xps2ImgUI.Attributes.OptionsHolder;

namespace Xps2ImgTests;

public sealed class OptionsFormatterTests
{
    // IgnoreErrors is formatted last: it is lost if preceding option value is formatted incorrectly.
    private static Options FormatAndParse(Options options)
    {
        options.IgnoreErrors = true;

        return Parser.Parse<Options>(Format(options), true)!;
    }

    private static string Format(Options options) =>
        new OptionsHolder<Options> { OptionsObject = options }.FormatCommandLine(false, true, null);

    [Test]
    [Arguments(@"\\server\share\file.xps", @"\\server\share\Images")]
    [Arguments(@"\\server\Team Files\file.xps", @"\\server\Team Files\Images")]
    [Arguments("//server/share/file.xps", "/Images")]
    [Arguments(@"C:\file.xps", @"\")]
    public async Task FormatCommandLine_PreservesLeadingPathSeparators(string srcFile, string outDir)
    {
        var options = FormatAndParse(new Options { SrcFile = srcFile, OutDir = outDir });

        await Assert.That(options.SrcFile).IsEqualTo(srcFile);
        await Assert.That(options.OutDir).IsEqualTo(outDir);
        await Assert.That(options.IgnoreErrors).IsTrue();
    }

    [Test]
    [Arguments("-file.xps", "-g")]
    [Arguments("-my file.xps", "-my images")]
    public async Task FormatCommandLine_PathStartingWithDashIsNotParsedAsOption(string srcFile, string outDir)
    {
        var options = FormatAndParse(new Options { SrcFile = srcFile, OutDir = outDir });

        await Assert.That(options.SrcFile).IsEqualTo(@".\" + srcFile);
        await Assert.That(options.OutDir).IsEqualTo(@".\" + outDir);
        await Assert.That(options.IgnoreErrors).IsTrue();
    }

    [Test]
    public async Task FormatCommandLine_MissingSourceFileIsNotReplacedWithOutputFolder()
    {
        var options = FormatAndParse(new Options { OutDir = @"C:\Images" });

        await Assert.That(options.SrcFile).IsNull();
        await Assert.That(options.OutDir).IsEqualTo(@"C:\Images");
    }

    [Test]
    [Arguments(@"C:\A&B")]
    [Arguments(@"C:\A^B")]
    [Arguments(@"C:\Images(1)")]
    public async Task FormatCommandLine_QuotesCmdSpecialCharacters(string outDir)
    {
        var options = new Options { SrcFile = "file.xps", OutDir = outDir };

        await Assert.That(Format(options)).Contains($"\"{outDir}\"");
        await Assert.That(FormatAndParse(options).OutDir).IsEqualTo(outDir);
    }

    [Test]
    [Arguments("C:\\Im\"ag\"es", null)]
    [Arguments("C:\\My Images\" -p 1", null)]
    [Arguments("C:\\My Images\"", @"C:\My Images")]
    [Arguments("\"C:\\My Images\"", @"C:\My Images")]
    public async Task Parse_ReportsPathWithEmbeddedQuotes(string outDir, string? expectedOutDir)
    {
        string? invalidProperty = null;

        var options = Parser.Parse<Options>(["file.xps", outDir], Parser.ApplicationName, true, (propertyName, _) => invalidProperty = propertyName)!;

        await Assert.That(options.OutDir).IsEqualTo(expectedOutDir);
        await Assert.That(invalidProperty).IsEqualTo(expectedOutDir is null ? nameof(Options.OutDir) : null);
    }

    [Test]
    [Arguments("scan=")]
    [Arguments("=")]
    public async Task FormatCommandLine_PreservesTrailingEqualsSign(string imageName)
    {
        var options = FormatAndParse(new Options { SrcFile = "file.xps", ImageName = imageName });

        await Assert.That(options.ImageName).IsEqualTo(imageName);
        await Assert.That(options.IgnoreErrors).IsTrue();
    }
}
