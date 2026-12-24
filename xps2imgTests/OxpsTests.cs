using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

using Xps2ImgLib;
using Xps2ImgLib.Oxps;

namespace Xps2ImgTests;

public sealed class OxpsTests
{
    private const string Oxps = OxpsConverter.OxpsNamespace;
    private const string Xps  = OxpsConverter.XpsNamespace;

    // Uses shared dictionary with indirectly used entry and image path relative to the dictionary.
    private const string SharedDictionaryPage =
        """
        <FixedPage xmlns="{ns}" Width="100" Height="100" xml:lang="en-US">
          <FixedPage.Resources><ResourceDictionary Source="../Resources/Shared.dict" /></FixedPage.Resources>
          <Path Data="M 0,0 L 50,0 50,50 0,50 Z" Fill="{StaticResource Image}" />
          <Canvas RenderTransform="1,0,0,1,50,50"><Path Data="{StaticResource Geometry}" Fill="#FF00FF00" /></Canvas>
        </FixedPage>
        """;

    private const string SharedDictionary =
        """
        <ResourceDictionary xmlns="{ns}" xmlns:x="{ns}/resourcedictionary-key">
          <MatrixTransform x:Key="Transform" Matrix="0.5,0,0,0.5,0,0" />
          <SolidColorBrush x:Key="Unused" Color="#FF0000FF" />
          <PathGeometry x:Key="Geometry" Figures="M 0,0 L 50,0 50,50 Z" Transform="{StaticResource Transform}" />
          <ImageBrush x:Key="Image" ImageSource="Images/1.png" Viewbox="0,0,2,2" ViewboxUnits="Absolute" Viewport="0,0,50,50" ViewportUnits="Absolute" />
        </ResourceDictionary>
        """;

    private const string CompatibilityPage =
        """
        <FixedPage xmlns="{ns}" xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006" xmlns:v2="urn:v2" mc:Ignorable="v2" Width="100" Height="100" xml:lang="en-US">
          <Path Data="M 10,10 L 90,10 90,90 Z" Fill="#FFFF0000" v2:Ignored="1" />
        </FixedPage>
        """;

    // External image is ignored by WPF.
    private const string ExternalImagePage =
        """
        <FixedPage xmlns="{ns}" Width="100" Height="100" xml:lang="en-US">
          <Path Data="M 10,10 L 90,10 90,90 Z" Fill="#FFFF0000" />
          <Path Data="M 0,0 L 50,0 50,50 Z">
            <Path.Fill><ImageBrush ImageSource="http://localhost/1.png" Viewbox="0,0,1,1" Viewport="0,0,1,1" ViewboxUnits="Absolute" ViewportUnits="Absolute" /></Path.Fill>
          </Path>
        </FixedPage>
        """;

    private readonly record struct Rendered(string Pixels, bool IsDocumentConverted);

    [Test]
    [Arguments(SharedDictionaryPage, false)]
    [Arguments(CompatibilityPage, true)]
    [Arguments(ExternalImagePage, true)]
    public async Task Page_IsRenderedAsXps(string page, bool isDocumentConverted)
    {
        using var folder = new TempFolder();

        // Content only matters.
        var oxpsFile = folder.CreateDocument("oxps.xps", Oxps, page);
        var xpsFile  = folder.CreateDocument("xps.oxps", Xps, page);

        var oxps = StaThread.Run(() =>
        {
            using var paginator = OxpsPaginator.TryOpen(oxpsFile)!;
            return new Rendered(Render(paginator), paginator.IsDocumentConverted);
        });

        var xps = StaThread.Run(() =>
        {
            using var document = new System.Windows.Xps.Packaging.XpsDocument(xpsFile, FileAccess.Read);
            return Render(document.GetFixedDocumentSequence().DocumentPaginator);
        });

        await Assert.That(xps).IsNotEqualTo(Convert.ToBase64String(new byte[100 * 100 * 4]));
        await Assert.That(oxps).IsEqualTo(new Rendered(xps, isDocumentConverted));
    }

    [Test]
    public async Task Converter_ConvertsOxpsPages()
    {
        using var folder = new TempFolder();

        var fileName = folder.CreateDocument("document.oxps", Oxps, SharedDictionaryPage, CompatibilityPage, SharedDictionaryPage);

        using (var converter = Converter.Create(fileName))
        {
            converter.Convert(CreateParameters(converter, folder.Path));
        }

        await Assert.That(Directory.GetFiles(folder.Path, "*.png").Length).IsEqualTo(3);

        // Document is closed.
        File.Delete(fileName);
    }

    [Test]
    [Arguments("""<ObjectDataProvider xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" />""")]
    [Arguments("""<Glyphs xml:base="http://localhost/" FontUri="1.odttf" FontRenderingEmSize="10" OriginX="0" OriginY="0" UnicodeString="1" Fill="#FF000000" />""")]
    [Arguments("""<Canvas""")]
    public async Task Converter_RejectsInvalidPage(string content)
    {
        using var folder = new TempFolder();

        var page = $$"""<FixedPage xmlns="{ns}" Width="100" Height="100" xml:lang="en-US">{{content}}</FixedPage>""";

        var fileName = folder.CreateDocument("document.oxps", Oxps, SharedDictionaryPage, page);

        using var converter = Converter.Create(fileName);

        var exception = await Assert.That(() => converter.Convert(CreateParameters(converter, folder.Path))).Throws<ConversionFailedException>();

        await Assert.That(exception!.Page).IsEqualTo(2);
    }

    // WPF is able to load the existing cursor, so the page is converted unless it is checked.
    [Test]
    [Arguments("""<Canvas Cursor="{cursor}" />""")]
    [Arguments("""<Canvas><Canvas.Cursor>{cursor}</Canvas.Cursor></Canvas>""")]
    [Arguments("""<Canvas FrameworkElement.Cursor="{cursor}" />""")]
    [Arguments("""<Canvas xmlns:wpf="http://schemas.microsoft.com/winfx/2006/xaml/presentation" wpf:FrameworkElement.Cursor="{cursor}" />""")]
    [Arguments("""<FixedPage.Resources><ResourceDictionary Source="../Resources/Shared.dict" /></FixedPage.Resources><Path Data="M 0,0 L 50,0 50,50 Z" Fill="{StaticResource Visual}" />""")]
    public async Task Converter_RejectsCursor(string content)
    {
        using var folder = new TempFolder();

        folder.SharedDictionary = AddCursor(
            """
            <ResourceDictionary xmlns="{ns}" xmlns:x="{ns}/resourcedictionary-key">
              <VisualBrush x:Key="Visual" Viewbox="0,0,1,1" Viewport="0,0,1,1" ViewboxUnits="Absolute" ViewportUnits="Absolute">
                <VisualBrush.Visual><Canvas Cursor="{cursor}" /></VisualBrush.Visual>
              </VisualBrush>
            </ResourceDictionary>
            """);

        var page = AddCursor($$"""<FixedPage xmlns="{ns}" Width="100" Height="100" xml:lang="en-US">{{content}}</FixedPage>""");

        foreach (var ns in new[] { Xps, Oxps })
        {
            // Dictionary is shared by the last two pages.
            var fileName = folder.CreateDocument(ns == Xps ? "document.xps" : "document.oxps", ns, CompatibilityPage, page, page);

            using var converter = Converter.Create(fileName);

            List<ConversionFailedException> exceptions = [];
            converter.OnError += (_, args) => exceptions.Add((ConversionFailedException)args.Exception);

            var parameters = CreateParameters(converter, folder.Path);
            parameters.IgnoreErrors = true;

            converter.Convert(parameters);

            await Assert.That(string.Join(',', exceptions.ConvertAll(static ex => ex.Page))).IsEqualTo("2,3");
            await Assert.That(exceptions.TrueForAll(static ex => ex.Message.Contains("Cursor"))).IsTrue();
        }
    }

    [Test]
    [Arguments("""<FixedDocument xmlns="{ns}" Cursor="{cursor}"><PageContent Source="../Pages/1.fpage" /></FixedDocument>""")]
    [Arguments("""<FixedDocument xmlns="{ns}"><PageContent><FixedPage Width="100" Height="100"><Canvas Cursor="{cursor}" /></FixedPage></PageContent></FixedDocument>""")]
    // WPF loads the first page along with the document.
    [Arguments("""<FixedDocument xmlns="{ns}"><PageContent Source="../Pages/2.fpage" /><PageContent Source="../Pages/1.fpage" /></FixedDocument>""")]
    // WPF uses the second page only.
    [Arguments("""<FixedDocument xmlns="{ns}" xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006" xmlns:v2="urn:v2"><mc:AlternateContent><mc:Choice Requires="v2"><PageContent Source="../Pages/1.fpage" /></mc:Choice><mc:Fallback><PageContent Source="../Pages/2.fpage" /></mc:Fallback></mc:AlternateContent></FixedDocument>""")]
    public async Task Converter_RejectsDocumentWithCursor(string document)
    {
        using var folder = new TempFolder();

        folder.Document = AddCursor(document);

        var fileName = folder.CreateDocument("document.xps", Xps,
            SharedDictionaryPage,
            AddCursor("""<FixedPage xmlns="{ns}" Width="100" Height="100"><Canvas Cursor="{cursor}" /></FixedPage>"""));

        var exception = await Assert.That(() => Converter.Create(fileName).Dispose()).Throws<InvalidDataException>();

        await Assert.That(exception!.Message).Contains("Cursor");
    }

    private static string AddCursor(string markup) =>
        markup.Replace("{cursor}", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Cursors", "aero_arrow.cur"));

    [Test]
    // The same document is used twice.
    [Arguments("""<FixedDocumentSequence xmlns="{ns}"><DocumentReference Source="Documents/1.fdoc" /><DocumentReference Source="Documents/1.fdoc" /></FixedDocumentSequence>""", null, 2)]
    [Arguments("""<FixedDocumentSequence xmlns="{ns}" xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006" xmlns:v2="urn:v2"><mc:AlternateContent><mc:Choice Requires="v2"><DocumentReference Source="Documents/1.fdoc" /></mc:Choice><mc:Fallback><DocumentReference Source="Documents/1.fdoc" /></mc:Fallback></mc:AlternateContent></FixedDocumentSequence>""", null, 1)]
    // Extensions are ignored by WPF.
    [Arguments(null, """<FixedDocument xmlns="{ns}" xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006" xmlns:v2="urn:v2" mc:Ignorable="v2"><PageContent v2:Source="http://localhost/" v2:Cursor="1" Source="../Pages/1.fpage"><v2:Cursor Cursor="1" /></PageContent></FixedDocument>""", 1)]
    public async Task Converter_ConvertsValidDocument(string? sequence, string? document, int pageCount)
    {
        using var folder = new TempFolder();

        folder.Sequence = sequence;
        folder.Document = document;

        using var converter = Converter.Create(folder.CreateDocument("document.xps", Xps, SharedDictionaryPage));

        converter.Convert(CreateParameters(converter, folder.Path));

        await Assert.That(Directory.GetFiles(folder.Path, "*.png").Length).IsEqualTo(pageCount);
    }

    [Test]
    [Arguments(null, """<FixedPage xmlns="{ns}" Width="100" Height="100"><Canvas Cursor="{cursor}" /></FixedPage>""")]
    [Arguments("""<FixedDocument xmlns="{ns}" Unknown="1"><PageContent Source="../Pages/1.fpage" /><PageContent Source="../Pages/2.fpage" /><PageContent Source="../Pages/3.fpage" /></FixedDocument>""", CompatibilityPage)]
    public async Task Converter_ConvertsDocumentOnceIfItIsInvalid(string? document, string firstPage)
    {
        using var folder = new TempFolder();

        folder.Document = document;

        var fileName = folder.CreateDocument("document.oxps", Oxps,
            AddCursor(firstPage),
            CompatibilityPage,
            SharedDictionaryPage);

        using var converter = Converter.Create(fileName);

        List<ConversionFailedException> exceptions = [];
        converter.OnError += (_, args) => exceptions.Add((ConversionFailedException)args.Exception);

        var parameters = CreateParameters(converter, folder.Path);
        parameters.IgnoreErrors = true;

        converter.Convert(parameters);

        await Assert.That(string.Join(',', exceptions.ConvertAll(static ex => ex.Page))).IsEqualTo("1,2");
        await Assert.That(exceptions[1].InnerException).IsSameReferenceAs(exceptions[0].InnerException);
        await Assert.That(Directory.GetFiles(folder.Path, "*.png").Length).IsEqualTo(1);
    }

    [Test]
    public async Task Converter_IgnoresInvalidPageWhichIsNotRequested()
    {
        using var folder = new TempFolder();

        // The whole document is converted because of the first page.
        var fileName = folder.CreateDocument("document.oxps", Oxps, CompatibilityPage, "<FixedPage");

        using var converter = Converter.Create(fileName);

        var parameters = CreateParameters(converter, folder.Path);
        parameters.EndPage = 1;

        converter.Convert(parameters);

        await Assert.That(Directory.GetFiles(folder.Path, "*.png").Length).IsEqualTo(1);
    }

    [Test]
    [Arguments("""<Canvas Name="Canvas" />""", true)]
    [Arguments("""<Canvas Cursor="1.cur" />""", false)]
    [Arguments("""<Canvas><Canvas.Cursor>1.cur</Canvas.Cursor></Canvas>""", false)]
    [Arguments("""<Glyphs FontUri="\\localhost\1.odttf" />""", false)]
    [Arguments("""<Glyphs xml:base="http://localhost/" FontUri="1.odttf" />""", false)]
    public async Task IsSafe_AcceptsXpsMarkupOnly(string content, bool isSafe) =>
        await Assert.That(OxpsMarkup.IsSafe(XDocument.Parse($"""<FixedPage xmlns="{Xps}">{content}</FixedPage>"""))).IsEqualTo(isSafe);

    [Test]
    [Arguments("en-US", "Page markup is invalid.", "Unexpected: Unknown PageCrop value '42'.", "Document is already closed.")]
    [Arguments("uk-UA", "Розмітка сторінки некоректна.", "Неочікувана помилка: Невідоме значення PageCrop '42'.", "Документ уже закрито.")]
    public async Task Converter_LocalizesExceptions(string culture, string invalidPage, string unknownPageCrop, string closedDocument)
    {
        const string page =
            """
            <FixedPage xmlns="{ns}" Width="100" Height="100" xml:lang="en-US">
              <ObjectDataProvider xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" />
            </FixedPage>
            """;

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

        using var folder = new TempFolder();

        var invalidFile = folder.CreateDocument("invalid.oxps", Oxps, page);
        var validFile   = folder.CreateDocument("valid.oxps", Oxps, SharedDictionaryPage);

        await Assert.That(GetMessage(invalidFile, PageCrop.None)).IsEqualTo(invalidPage);
        await Assert.That(GetMessage(validFile, (PageCrop)42)).StartsWith(unknownPageCrop);
        await Assert.That(GetMessage(validFile, PageCrop.None, true)).IsEqualTo(closedDocument);

        string? GetMessage(string fileName, PageCrop pageCrop, bool close = false)
        {
            using var converter = Converter.Create(fileName);

            var parameters = CreateParameters(converter, folder.Path);
            parameters.PageCrop = pageCrop;

            if (close)
            {
                converter.Dispose();
            }

            try
            {
                converter.Convert(parameters);
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }
    }

    [Test]
    public async Task ConvertNamespaces_KeepsText()
    {
        var document = XDocument.Parse($"""<FixedPage xmlns="{Oxps}" xmlns:x="{Oxps}/resourcedictionary-key"><Glyphs x:Key="1" UnicodeString="{Oxps}" /></FixedPage>""");

        OxpsConverter.ConvertNamespaces(document);

        await Assert.That(document.ToString(SaveOptions.DisableFormatting))
            .IsEqualTo($"""<FixedPage xmlns="{Xps}" xmlns:x="{Xps}/resourcedictionary-key"><Glyphs x:Key="1" UnicodeString="{Oxps}" /></FixedPage>""");
    }

    private static Converter.Parameters CreateParameters(Converter converter, string outputDir) => new Converter.Parameters
    {
        StartPage = 1,
        EndPage   = converter.PageCount,
        ImageType = ImageType.Png,
        Dpi       = 96,
        PageCrop  = PageCrop.Crop,
        OutputDir = outputDir
    };

    private static string Render(System.Windows.Documents.DocumentPaginator paginator)
    {
        using var page = paginator.GetPage(0);

        var bitmap = new RenderTargetBitmap((int)page.Size.Width, (int)page.Size.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(page.Visual);

        var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);

        return Convert.ToBase64String(pixels);
    }

    private sealed class TempFolder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("xps2img").FullName;

        public string SharedDictionary { get; set; } = OxpsTests.SharedDictionary;

        // Refers to the only document by default.
        public string? Sequence { get; set; }

        // Refers to all the pages by default.
        public string? Document { get; set; }

        public void Dispose() =>
            Directory.Delete(Path, true);

        public string CreateDocument(string name, string ns, params string[] pages)
        {
            var fileName = System.IO.Path.Combine(Path, name);

            using var zip = ZipFile.Open(fileName, ZipArchiveMode.Create);

            AddText("[Content_Types].xml",
                """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml" />
                  <Default Extension="fdseq" ContentType="application/vnd.ms-package.xps-fixeddocumentsequence+xml" />
                  <Default Extension="fdoc" ContentType="application/vnd.ms-package.xps-fixeddocument+xml" />
                  <Default Extension="fpage" ContentType="application/vnd.ms-package.xps-fixedpage+xml" />
                  <Default Extension="dict" ContentType="application/vnd.ms-package.xps-resourcedictionary+xml" />
                  <Default Extension="png" ContentType="image/png" />
                </Types>
                """);

            AddRelationships("_rels/.rels", "fixedrepresentation", "/FixedDocumentSequence.fdseq");
            AddText("FixedDocumentSequence.fdseq", Sequence ?? """<FixedDocumentSequence xmlns="{ns}"><DocumentReference Source="Documents/1.fdoc" /></FixedDocumentSequence>""");

            List<string> pageContents = [];

            for (var i = 1; i <= pages.Length; i++)
            {
                pageContents.Add($"""<PageContent Source="../Pages/{i}.fpage" />""");
                AddText($"Pages/{i}.fpage", pages[i - 1]);
                AddRelationships($"Pages/_rels/{i}.fpage.rels", "required-resource", "/Resources/Shared.dict", "/Resources/Images/1.png");
            }

            AddText("Documents/1.fdoc", Document ?? $$"""<FixedDocument xmlns="{ns}">{{string.Concat(pageContents)}}</FixedDocument>""");
            AddText("Resources/Shared.dict", SharedDictionary);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgr32, null, new[] { 0xFF0000, 0x00FF00, 0x0000FF, 0x808080 }, 8)));

            using var image = new MemoryStream();
            encoder.Save(image);
            Add("Resources/Images/1.png", image.ToArray());

            return fileName;

            void AddRelationships(string part, string type, params string[] targets)
            {
                List<string> relationships = [];

                foreach (var target in targets)
                {
                    relationships.Add($$"""<Relationship Id="R{{relationships.Count}}" Type="{ns}/{{type}}" Target="{{target}}" />""");
                }

                AddText(part, $"""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">{string.Concat(relationships)}</Relationships>""");
            }

            void AddText(string part, string text) =>
                Add(part, System.Text.Encoding.UTF8.GetBytes(text.Replace("{ns}", ns)));

            void Add(string part, byte[] content)
            {
                using var stream = zip.CreateEntry(part).Open();
                stream.Write(content);
            }
        }
    }
}
