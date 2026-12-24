using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Xml;
using System.Xml.Linq;

namespace Xps2ImgLib.Oxps;

// Only the page markup is converted to XPS in memory, fonts and images are read from the original package.
// The whole document is converted only if there is a page which cannot be processed that way.
// ReSharper disable once IdentifierTypo
internal sealed class OxpsPaginator : DocumentPaginator, IDisposable
{
    private const string FixedRepresentation = OxpsConverter.OxpsNamespace + "/fixedrepresentation";

    private readonly string _oxpsFileName;
    private readonly Package _package;
    private readonly Uri _packageUri = new Uri($"oxps://{Guid.NewGuid():N}.oxps");
    private readonly Uri[] _pages;
    private readonly Dictionary<Uri, XDocument?> _sharedDictionaries = [];

    private OxpsConvertedDocument? _convertedDocument;

    // The document is not converted again if it is invalid.
    private ExceptionDispatchInfo? _convertedDocumentError;

    // The same page is requested several times if it is cropped.
    private FixedPage? _lastPage;
    private int _lastPageNumber;

    private OxpsPaginator(string oxpsFileName, Package package, Uri fixedDocumentSequence)
    {
        _oxpsFileName = oxpsFileName;
        _package = package;

        _pages = [.. FindSources(fixedDocumentSequence, "DocumentReference").SelectMany(document => FindSources(document, "PageContent"))];

        PackageStore.AddPackage(_packageUri, _package);
    }

    // Returns null if the document is not OXPS one.
    public static OxpsPaginator? TryOpen(string fileName)
    {
        var package = Package.Open(fileName, FileMode.Open, FileAccess.Read, FileShare.Read);

        OxpsPaginator? paginator = null;

        try
        {
            if (package.GetRelationshipsByType(FixedRepresentation).FirstOrDefault() is { } relationship)
            {
                paginator = new OxpsPaginator(fileName, package, PackUriHelper.ResolvePartUri(new Uri("/", UriKind.Relative), relationship.TargetUri));
            }

            return paginator;
        }
        finally
        {
            if (paginator is null)
            {
                package.Close();
            }
        }
    }

    // For tests.
    internal bool IsDocumentConverted => _convertedDocument is not null;

    public override bool IsPageCountValid => true;

    public override int PageCount => _pages.Length;

    public override Size PageSize { get; set; }

    public override IDocumentPaginatorSource Source => null!;

    public override DocumentPage GetPage(int pageNumber)
    {
        try
        {
            if (_lastPage is null || _lastPageNumber != pageNumber)
            {
                _lastPage = null;

                if (LoadPage(_pages[pageNumber]) is not { } page)
                {
                    return GetConvertedPage(pageNumber);
                }

                _lastPage = page;
                _lastPageNumber = pageNumber;
            }

            var size = new Size(_lastPage.Width, _lastPage.Height);
            var box  = new Rect(size);

            return new DocumentPage(_lastPage, size, box, box);
        }
        // Page markup or package is invalid.
        catch (Exception ex) when (IsInvalidContent(ex))
        {
            throw new ConversionFailedException(ex.Message, pageNumber + 1, ex);
        }
    }

    public void Dispose()
    {
        _lastPage = null;

        _convertedDocument?.Dispose();

        PackageStore.RemovePackage(_packageUri);
        _package.Close();
    }

    private FixedPage? LoadPage(Uri pagePart)
    {
        var markup = LoadMarkup(pagePart);

        OxpsMarkup.MergeSharedDictionaries(markup, pagePart, LoadSharedDictionary);

        if (!OxpsMarkup.IsSafe(markup))
        {
            return null;
        }

        using var stream = new MemoryStream();
        markup.Save(stream, SaveOptions.DisableFormatting);
        stream.Position = 0;

        var page = (FixedPage)XamlReader.Load(stream, new ParserContext { BaseUri = PackUriHelper.Create(_packageUri, pagePart) });

        var size = new Size(page.Width, page.Height);

        page.Measure(size);
        page.Arrange(new Rect(size));
        page.UpdateLayout();

        return page;
    }

    private DocumentPage GetConvertedPage(int pageNumber)
    {
        _convertedDocumentError?.Throw();

        try
        {
            _convertedDocument ??= new OxpsConvertedDocument(_oxpsFileName);
        }
        catch (Exception ex) when (IsInvalidContent(ex))
        {
            _convertedDocumentError = ExceptionDispatchInfo.Capture(ex);
            throw;
        }

        var page = _convertedDocument.DocumentPaginator.GetPage(pageNumber);

        // WPF returns empty page if its markup is invalid.
        return page.Size.IsEmpty ? throw new InvalidDataException(Resources.Strings.PageMarkupIsInvalid) : page;
    }

    private static bool IsInvalidContent(Exception ex) =>
        ex is XamlParseException or XmlException or InvalidDataException or FormatException or ArgumentException or InvalidOperationException;

    private XDocument? LoadSharedDictionary(Uri dictionaryPart)
    {
        if (!_sharedDictionaries.TryGetValue(dictionaryPart, out var dictionary))
        {
            dictionary = _package.PartExists(dictionaryPart) ? LoadMarkup(dictionaryPart) : null;
            _sharedDictionaries.Add(dictionaryPart, dictionary);
        }

        return dictionary;
    }

    private IEnumerable<Uri> FindSources(Uri part, string element) =>
        LoadMarkup(part).Root!
            .Elements(OxpsMarkup.Xps + element)
            .Select(reference => PackUriHelper.ResolvePartUri(part, new Uri(
                reference.Attribute("Source")?.Value ?? throw new InvalidDataException(string.Format(Resources.Strings.ElementAttributeIsMissingFormat, element, "Source")), UriKind.Relative)));

    private XDocument LoadMarkup(Uri part)
    {
        using var stream = _package.GetPart(part).GetStream(FileMode.Open, FileAccess.Read);

        var markup = OxpsConverter.Load(stream);
        OxpsConverter.ConvertNamespaces(markup);

        return markup;
    }
}
