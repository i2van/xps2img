using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Xps2ImgLib.Oxps;

// OXPS and XPS differ in markup namespaces and relationship types only.
internal static partial class OxpsConverter
{
    public const string OxpsNamespace = "http://schemas.openxps.org/oxps/v1.0";
    public const string XpsNamespace  = "http://schemas.microsoft.com/xps/2005/06";

    private const string ContentTypesPart     = "[Content_Types].xml";
    private const string XpsContentTypePrefix = "application/vnd.ms-package.xps-";

    private static readonly XNamespace ContentTypes = "http://schemas.openxmlformats.org/package/2006/content-types";

    private readonly record struct Piece(string PartName, int Index, ZipArchiveEntry Entry);

    public static void Convert(Stream oxpsStream, Stream xpsStream)
    {
        using var oxps = new ZipArchive(oxpsStream, ZipArchiveMode.Read, leaveOpen: true);
        using var xps  = new ZipArchive(xpsStream, ZipArchiveMode.Create, leaveOpen: true);

        // Part might be interleaved: <part>/[0].piece ... <part>/[n].last.piece.
        var parts = oxps.Entries
            .Where(static entry => !entry.FullName.EndsWith('/'))
            .Select(static entry => PieceRegex().Match(entry.FullName) is { Success: true } match
                ? new Piece(match.Groups["part"].Value, int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture), entry)
                : new Piece(entry.FullName, 0, entry))
            .GroupBy(static piece => piece.PartName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(static group => group.Key, static group => ReadPieces(group), StringComparer.OrdinalIgnoreCase);

        if (!parts.TryGetValue(ContentTypesPart, out var contentTypesPart))
        {
            throw new InvalidDataException(string.Format(Resources.Strings.DocumentPartIsMissingFormat, ContentTypesPart));
        }

        var contentTypes = Load(contentTypesPart);

        foreach (var (name, content) in parts)
        {
            Action<XDocument>? convert =
                name.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)
                    ? ConvertRelationships
                    : IsXpsMarkup(contentTypes, name)
                        ? ConvertNamespaces
                        : null;

            using var stream = xps.CreateEntry(name, CompressionLevel.NoCompression).Open();

            if (convert is null)
            {
                stream.Write(content);
                continue;
            }

            XDocument document;

            try
            {
                document = Load(content);
            }
            // Invalid page should not affect the other ones.
            catch (XmlException)
            {
                stream.Write(content);
                continue;
            }

            convert(document);
            Save(document, stream);
        }
    }

    // Text replace is not an option: the document text might contain the namespace.
    public static void ConvertNamespaces(XDocument document)
    {
        foreach (var element in document.Descendants())
        {
            element.Name = ConvertName(element.Name);
            element.ReplaceAttributes([.. element.Attributes().Select(static attribute =>
                attribute.IsNamespaceDeclaration
                    ? new XAttribute(attribute.Name, ConvertUri(attribute.Value))
                    : new XAttribute(ConvertName(attribute.Name), attribute.Value))]);
        }

        static XName ConvertName(XName name) =>
            XName.Get(name.LocalName, ConvertUri(name.NamespaceName));
    }

    // DTD is prohibited by default.
    public static XDocument Load(Stream stream)
    {
        using var reader = XmlReader.Create(stream);
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    private static XDocument Load(byte[] content)
    {
        using var stream = new MemoryStream(content);
        return Load(stream);
    }

    private static void Save(XDocument document, Stream stream)
    {
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        document.Save(writer);
    }

    private static void ConvertRelationships(XDocument document)
    {
        foreach (var type in document.Root!.Elements().Attributes("Type"))
        {
            type.Value = ConvertUri(type.Value);
        }
    }

    private static string ConvertUri(string uri) =>
        uri.StartsWith(OxpsNamespace, StringComparison.Ordinal)
            ? XpsNamespace + uri[OxpsNamespace.Length..]
            : uri;

    private static bool IsXpsMarkup(XDocument contentTypes, string partName)
    {
        var root = contentTypes.Root!;

        var type = Find("Override", "PartName", "/" + partName)
                   ?? Find("Default", "Extension", Path.GetExtension(partName).TrimStart('.'));

        return type?.Attribute("ContentType")?.Value is { } contentType
               && contentType.StartsWith(XpsContentTypePrefix, StringComparison.OrdinalIgnoreCase)
               && contentType.EndsWith("+xml", StringComparison.OrdinalIgnoreCase);

        XElement? Find(string element, string attribute, string value) =>
            root.Elements(ContentTypes + element)
                .FirstOrDefault(e => value.Equals(e.Attribute(attribute)?.Value, StringComparison.OrdinalIgnoreCase));
    }

    private static byte[] ReadPieces(IEnumerable<Piece> pieces)
    {
        using var buffer = new MemoryStream();

        foreach (var piece in pieces.OrderBy(static piece => piece.Index))
        {
            using var stream = piece.Entry.Open();
            stream.CopyTo(buffer);
        }

        return buffer.ToArray();
    }

    [GeneratedRegex(@"^(?<part>.+)/\[(?<index>\d+)\](\.last)?\.piece$", RegexOptions.IgnoreCase)]
    private static partial Regex PieceRegex();
}
