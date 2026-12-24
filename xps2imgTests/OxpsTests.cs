using System;
using System.Collections.Generic;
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
    [Arguments("""<Canvas Cursor="\\localhost\share\1.cur" />""")]
    [Arguments("""<Canvas><Canvas.Cursor>\\localhost\share\1.cur</Canvas.Cursor></Canvas>""")]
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
            AddText("FixedDocumentSequence.fdseq", """<FixedDocumentSequence xmlns="{ns}"><DocumentReference Source="Documents/1.fdoc" /></FixedDocumentSequence>""");

            List<string> pageContents = [];

            for (var i = 1; i <= pages.Length; i++)
            {
                pageContents.Add($"""<PageContent Source="../Pages/{i}.fpage" />""");
                AddText($"Pages/{i}.fpage", pages[i - 1]);
                AddRelationships($"Pages/_rels/{i}.fpage.rels", "required-resource", "/Resources/Shared.dict", "/Resources/Images/1.png");
            }

            AddText("Documents/1.fdoc", $$"""<FixedDocument xmlns="{ns}">{{string.Concat(pageContents)}}</FixedDocument>""");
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
