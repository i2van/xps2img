using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using CommandLine;

using Xps2Img.Shared.CommandLine;

using Xps2ImgLib;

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
    [Arguments("file.xps -p invalid", nameof(Options.Pages), "")]
    [Arguments("file.xps -f invalid", nameof(Options.FileType), "")]
    [Arguments("file.xps -f Png,Jpeg", nameof(Options.FileType), "")]
    [Arguments("file.xps -f 100", nameof(Options.FileType), "")]
    [Arguments("file.xps --clean -p", null, "'-p'")]
    [Arguments("file.xps -@ --clean", null, "'-@'")]
    [Arguments("file.xps --clean -@g", null, "'-@'")]
    [Arguments("file.xps --unknown --clean", null, "'--unknown'")]
    [Arguments("file.xps --clean=1", null, "'--clean=1'")]
    [Arguments(@"file.xps C:\Project Images --clean", null, "'Images'")]
    public async Task Parse_ReportsInvalidOptionsIfErrorsAreIgnored(string commandLine, string? expectedPropertyName, string expectedMessage)
    {
        List<ParseError> errors = [];

        var options = Parser.Parse<Options>(commandLine, Parser.ApplicationName, true, (propertyName, message) => errors.Add(new ParseError(propertyName, message)));

        await Assert.That(options).IsNotNull();
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0].PropertyName).IsEqualTo(expectedPropertyName);
        await Assert.That(errors[0].Message.Contains(expectedMessage)).IsTrue();
    }

    [Test]
    [Arguments("Auto", 0, true)]
    [Arguments("auto", 0, true)]
    [Arguments("High", (int)ProcessPriorityClass.High, true)]
    [Arguments("Автоматично", 0, false)]
    public async Task Parse_AcceptsOnlyEnglishValuesIfLanguageIsUkrainian(string value, int expectedPriority, bool isValid)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk-UA");

        List<ParseError> errors = [];

        var options = Parser.Parse<Options>(["file.xps", "-c", value], Parser.ApplicationName, true, (propertyName, message) => errors.Add(new ParseError(propertyName, message)))!;

        await Assert.That((int)options.ProcessPriority).IsEqualTo(expectedPriority);
        await Assert.That(errors.Count).IsEqualTo(isValid ? 0 : 1);
    }

    [Test]
    public async Task GetUsageString_ListsAutoProcessPriorityInEnglishIfLanguageIsUkrainian()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk-UA");

        var usage = Parser.GetUsageString<Options>();
        var processPriority = usage[usage.IndexOf("--process-priority")..usage.IndexOf("--cpu-affinity")];

        await Assert.That(Regex.IsMatch(processPriority, @"^\s+auto\s+idle\s", RegexOptions.Multiline)).IsTrue();
    }

    [Test]
    public async Task FormatCommandLine_AutoIsNotLocalizedIfLanguageIsUkrainian()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk-UA");

        await Assert.That(Format(new Options { SrcFile = "file.xps", ProcessorsNumber = int.MaxValue })).Contains("=Auto");
    }

    private readonly record struct ParseError(string? PropertyName, string Message);

    [Test]
    public async Task Parse_UnexpectedArgumentIsInvalid() =>
        await Assert.That(Parser.Parse<Options>("file.xps images extra", false)).IsNull();

    [Test]
    public async Task Parse_ReportsSpecifiedOptionsEvenIfValueIsDefault()
    {
        List<string> names = [];

        Parser.Parse<Options>("file.xps --clean -f png", Parser.ApplicationName, true, null, names.Add);

        await Assert.That(string.Join(',', names)).IsEqualTo("Clean,FileType,SrcFile");
    }

    // Same as UIOptions: option of the derived class goes before unnamed options.
    private sealed class DerivedOptions : Options
    {
        [Option(ShortOptions.SilentMode, ArgumentExpectancy.No)]
        public override bool Silent { get; set; }
    }

    [Test]
    [Arguments("file.xps images -s")]
    [Arguments("--silent file.xps images")]
    public async Task Parse_UnnamedOptionsAreSetIfDerivedClassHasOptions(string commandLine)
    {
        var options = Parser.Parse<DerivedOptions>(commandLine, false);

        await Assert.That(options).IsNotNull();
        await Assert.That(options!.SrcFile).IsEqualTo("file.xps");
        await Assert.That(options.OutDir).IsEqualTo("images");
        await Assert.That(options.Silent).IsTrue();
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

    [Test]
    [Arguments(ImageType.Png, false)]
    [Arguments(ImageType.Jpeg, true)]
    public async Task FormatCommandLine_SkipsFilteredOption(ImageType fileType, bool isFormatted)
    {
        var options = new OptionsHolder<Options> { OptionsObject = new Options { FileType = fileType, JpegQuality = 42 } };

        await Assert.That(options.FormatCommandLine(false, false, null).Contains("42")).IsEqualTo(isFormatted);
    }
}
