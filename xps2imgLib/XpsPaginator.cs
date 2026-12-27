using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Xps.Packaging;
using System.Xml;

using Xps2ImgLib.Oxps;

namespace Xps2ImgLib;

// WPF does not load external images, fonts, etc. of XPS document, but it does load external cursors, i.e., any file or URL.
// Cursors are not defined by XPS, so markup is checked for them before it is loaded by WPF.
internal sealed class XpsPaginator : DocumentPaginator
{
    private const string FixedRepresentation = OxpsConverter.XpsNamespace + "/fixedrepresentation";

    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    // All the namespaces defined by WPF, XPS one included, start with it.
    private const string WpfNamespacePrefix = "http://schemas.microsoft.com/";

    private const string XmlNamespace   = "http://www.w3.org/XML/1998/namespace";
    private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    private readonly Package _package;
    private readonly DocumentPaginator _paginator;

    // Null if page is a part of the document markup.
    private readonly List<Uri?> _pages = [];
    private readonly HashSet<Uri> _checkedParts = [];

    private XpsPaginator(Package package, Func<FixedDocumentSequence> getFixedDocumentSequence)
    {
        _package = package;

        foreach (var relationship in package.GetRelationshipsByType(FixedRepresentation))
        {
            CheckMarkup(ResolvePart(new Uri("/", UriKind.Relative), relationship.TargetUri.OriginalString), _pages, true);
        }

        _paginator = getFixedDocumentSequence().DocumentPaginator;
        _paginator.ComputePageCount();

        // WPF might skip some pages because of markup compatibility, so it is not known which ones are used.
        if (_pages.Count != _paginator.PageCount)
        {
            _pages.ForEach(CheckPage);
            _pages.Clear();
        }
    }

    // Returns null if there is no document in the package.
    public static XpsPaginator? TryCreate(XpsDocument xpsDocument, Package package) =>
        package.GetRelationshipsByType(FixedRepresentation).Any()
            ? new XpsPaginator(package, xpsDocument.GetFixedDocumentSequence)
            : null;

    public override bool IsPageCountValid => _paginator.IsPageCountValid;

    public override int PageCount => _paginator.PageCount;

    public override Size PageSize
    {
        get => _paginator.PageSize;
        set => _paginator.PageSize = value;
    }

    public override IDocumentPaginatorSource Source => _paginator.Source;

    public override DocumentPage GetPage(int pageNumber)
    {
        if (pageNumber < _pages.Count)
        {
            CheckPage(_pages[pageNumber]);
        }

        return _paginator.GetPage(pageNumber);
    }

    private void CheckPage(Uri? page)
    {
        if (page is null)
        {
            return;
        }

        try
        {
            CheckPart(page);
        }
        catch
        {
            // Parts which refer to the invalid one might be already there.
            _checkedParts.Clear();
            throw;
        }
    }

    private void CheckPart(Uri part)
    {
        if (_checkedParts.Add(part))
        {
            CheckMarkup(part);
        }
    }

    // Pages are null if the part is not a document. Documents are referenced by the sequence only, so there are no circular references.
    private void CheckMarkup(Uri part, List<Uri?>? pages = null, bool isSequence = false)
    {
        if (!_package.PartExists(part))
        {
            throw new InvalidDataException(string.Format(Resources.Strings.DocumentPartIsMissingFormat, part));
        }

        // Checked after the part is closed.
        List<Uri> parts = [];

        var isFirstPage = true;
        var isCompatibilityUsed = false;

        using (var stream = _package.GetPart(part).GetStream(FileMode.Open, FileAccess.Read))
        // DTD is prohibited by default.
        using (var reader = XmlReader.Create(stream))
        {
            while (reader.Read())
            {
                if (reader.NodeType != XmlNodeType.Element)
                {
                    continue;
                }

                var element = reader.LocalName;
                var isExtension = IsExtension(reader.NamespaceURI);

                if (!isExtension && (IsProperty(element, "Cursor") || element.EndsWith(".Source", StringComparison.Ordinal)))
                {
                    throw NotAllowed(element);
                }

                var source = CheckAttributes(reader, ref isCompatibilityUsed);

                if (isExtension)
                {
                    continue;
                }

                switch (element)
                {
                    case "ResourceDictionary" when source is not null:
                        parts.Add(ResolvePart(part, source));
                        break;

                    case "DocumentReference" when !isSequence:
                    case "PageContent" when pages is null:
                        throw NotAllowed(element);

                    case "DocumentReference" when source is not null:
                        CheckMarkup(ResolvePart(part, source), pages);
                        break;

                    case "PageContent":
                        var page = source is null ? null : ResolvePart(part, source);
                        pages!.Add(page);

                        // WPF loads the first page along with the document. Any page might be the first one if markup compatibility is used.
                        if (page is not null && (isFirstPage || isCompatibilityUsed))
                        {
                            parts.Add(page);
                        }

                        isFirstPage = false;
                        break;
                }
            }
        }

        parts.ForEach(CheckPart);
    }

    // Returns value of the source attribute.
    private static string? CheckAttributes(XmlReader reader, ref bool isCompatibilityUsed)
    {
        string? source = null;

        var elementNamespace = reader.NamespaceURI;

        while (reader.MoveToNextAttribute())
        {
            if (reader.NamespaceURI == XmlnsNamespace)
            {
                isCompatibilityUsed |= reader.Value == CompatibilityNamespace;
                continue;
            }

            var name = reader.LocalName;

            // Attribute without prefix belongs to its element.
            var isExtension = IsExtension(reader.NamespaceURI.Length == 0 ? elementNamespace : reader.NamespaceURI);

            // Base URI affects the way sources are resolved.
            if ((!isExtension && IsProperty(name, "Cursor")) || (name == "base" && reader.NamespaceURI == XmlNamespace))
            {
                throw NotAllowed(reader.Name);
            }

            if (!isExtension && IsProperty(name, "Source"))
            {
                source = source is null ? reader.Value : throw NotAllowed(reader.Name);
            }
        }

        return source;
    }

    // WPF either ignores content of unknown namespace or fails. Anything else, e.g., clr-namespace, is not an extension.
    private static bool IsExtension(string ns) =>
        (ns.StartsWith("http://", StringComparison.Ordinal) || ns.StartsWith("https://", StringComparison.Ordinal) || ns.StartsWith("urn:", StringComparison.Ordinal))
        && !ns.StartsWith(WpfNamespacePrefix, StringComparison.OrdinalIgnoreCase);

    // Property might be prefixed with the type name.
    private static bool IsProperty(string name, string property) =>
        name.EndsWith(property, StringComparison.Ordinal)
        && (name.Length == property.Length || name[^(property.Length + 1)] == '.');

    private static Uri ResolvePart(Uri part, string source)
    {
        if (OxpsMarkup.IsExternal(source) || source.TrimStart().StartsWith('{'))
        {
            throw NotAllowed(source);
        }

        try
        {
            return PackUriHelper.ResolvePartUri(part, new Uri(source, UriKind.Relative));
        }
        catch (Exception ex) when (ex is ArgumentException or UriFormatException)
        {
            throw NotAllowed(source);
        }
    }

    private static InvalidDataException NotAllowed(string content) =>
        new InvalidDataException(string.Format(Resources.Strings.DocumentContentIsNotAllowedFormat, content));
}
