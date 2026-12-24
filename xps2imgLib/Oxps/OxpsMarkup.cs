using System;
using System.Collections.Generic;
using System.IO.Packaging;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Xps2ImgLib.Oxps;

// Page markup which is already converted to XPS namespaces.
internal static partial class OxpsMarkup
{
    public static readonly XNamespace Xps = OxpsConverter.XpsNamespace;

    private static readonly XName ResourceDictionary = Xps + "ResourceDictionary";
    private static readonly XName Key = XNamespace.Get(OxpsConverter.XpsNamespace + "/resourcedictionary-key") + "Key";

    private static readonly HashSet<string> AllowedElements =
    [
        "FixedPage", "Canvas", "Glyphs", "Path", "ResourceDictionary",
        "PathGeometry", "PathFigure", "ArcSegment", "PolyBezierSegment", "PolyLineSegment", "PolyQuadraticBezierSegment",
        "MatrixTransform", "SolidColorBrush", "ImageBrush", "VisualBrush",
        "LinearGradientBrush", "RadialGradientBrush", "GradientStop"
    ];

    private static readonly HashSet<string> AllowedProperties =
    [
        // Common.
        "Name", "Width", "Height", "ContentBox", "BleedBox", "Resources", "RenderTransform", "Clip", "Opacity", "OpacityMask", "SnapsToDevicePixels",
        "RenderOptions.EdgeMode", "FixedPage.NavigateUri", "AutomationProperties.Name", "AutomationProperties.HelpText",
        // Glyphs.
        "BidiLevel", "CaretStops", "DeviceFontName", "Fill", "FontRenderingEmSize", "FontUri", "OriginX", "OriginY",
        "IsSideways", "Indices", "UnicodeString", "StyleSimulations",
        // Path.
        "Data", "Stroke", "StrokeDashArray", "StrokeDashCap", "StrokeDashOffset", "StrokeEndLineCap", "StrokeStartLineCap",
        "StrokeLineJoin", "StrokeMiterLimit", "StrokeThickness",
        // Geometry.
        "Figures", "FillRule", "Transform", "IsClosed", "IsFilled", "StartPoint", "IsStroked", "Points",
        "Point", "Size", "RotationAngle", "IsLargeArc", "SweepDirection", "Matrix",
        // Brushes.
        "Color", "ImageSource", "Visual", "Viewbox", "Viewport", "TileMode", "ViewboxUnits", "ViewportUnits",
        "ColorInterpolationMode", "SpreadMethod", "MappingMode", "EndPoint", "GradientStops", "Offset",
        "Center", "GradientOrigin", "RadiusX", "RadiusY"
    ];

    // Replaces shared dictionaries with their entries used by the page: WPF is not able to load them from OXPS.
    public static void MergeSharedDictionaries(XDocument markup, Uri pagePart, Func<Uri, XDocument?> loadDictionary)
    {
        XElement[] references = [.. markup.Descendants(ResourceDictionary).Where(static dictionary => dictionary.Attribute("Source") is not null)];

        if (references.Length == 0)
        {
            return;
        }

        var usedKeys = FindResourceKeys(markup.Root!).ToHashSet();

        // Entry might refer to the preceding ones only, so indirectly used entries are found by going backwards.
        foreach (var reference in references.Reverse())
        {
            var source = reference.Attribute("Source")!;

            if (IsExternal(source.Value))
            {
                continue;
            }

            var dictionaryPart = PackUriHelper.ResolvePartUri(pagePart, new Uri(source.Value, UriKind.Relative));

            if (loadDictionary(dictionaryPart)?.Root is not { } dictionary || dictionary.Name != ResourceDictionary || dictionary.Attribute("Source") is not null)
            {
                continue;
            }

            source.Remove();

            foreach (var entry in dictionary.Elements().Reverse())
            {
                if (entry.Attribute(Key)?.Value is not { } key || !usedKeys.Contains(key))
                {
                    continue;
                }

                usedKeys.UnionWith(FindResourceKeys(entry));

                var usedEntry = new XElement(entry);
                MakeUrisAbsolute(usedEntry, dictionaryPart);
                reference.AddFirst(usedEntry);
            }
        }
    }

    // XamlReader is able to create any object and to load external files, so only markup defined by XPS is allowed.
    public static bool IsSafe(XDocument markup)
    {
        return markup.Root!.Name == Xps + "FixedPage" && markup.Descendants().All(IsElementSafe);

        static bool IsElementSafe(XElement element)
        {
            var name = element.Name.LocalName.Split('.', 2);

            return element.Name.Namespace == Xps
                   && AllowedElements.Contains(name[0])
                   && (name.Length == 1 || AllowedProperties.Contains(name[1]))
                   && element.Nodes().OfType<XText>().All(static text => string.IsNullOrWhiteSpace(text.Value))
                   && element.Attributes().All(static attribute => attribute.IsNamespaceDeclaration || IsAttributeSafe(attribute));
        }

        static bool IsAttributeSafe(XAttribute attribute)
        {
            var name  = attribute.Name;
            var value = attribute.Value.TrimStart();
            var isMarkupExtension = value.StartsWith('{');

            if (name.Namespace != XNamespace.None)
            {
                return !isMarkupExtension && (name == Key || name == XNamespace.Xml + "lang" || name == XNamespace.Xml + "space");
            }

            return AllowedProperties.Contains(name.LocalName) && name.LocalName switch
            {
                "UnicodeString" => !isMarkupExtension || value.StartsWith("{}", StringComparison.Ordinal),
                "FontUri" or "ImageSource" => !isMarkupExtension && !IsExternal(value),
                _ => (!isMarkupExtension || value.StartsWith("{StaticResource ", StringComparison.Ordinal))
                     // Refers to the color profile.
                     && !value.StartsWith("ContextColor", StringComparison.OrdinalIgnoreCase)
            };
        }
    }

    private static IEnumerable<string> FindResourceKeys(XElement element) =>
        element.DescendantsAndSelf().Attributes()
            .SelectMany(static attribute => StaticResourceRegex().Matches(attribute.Value))
            .Select(static match => match.Groups["key"].Value);

    // URIs are relative to the dictionary, not to the page.
    private static void MakeUrisAbsolute(XElement element, Uri dictionaryPart)
    {
        foreach (var attribute in element.DescendantsAndSelf().Attributes().Where(static attribute => attribute.Name.LocalName is "FontUri" or "ImageSource"))
        {
            var value = attribute.Value;

            if (value.StartsWith('{') || IsExternal(value))
            {
                continue;
            }

            var fragmentIndex = value.IndexOf('#');
            var fragment = fragmentIndex < 0 ? string.Empty : value[fragmentIndex..];

            attribute.Value = PackUriHelper.ResolvePartUri(dictionaryPart, new Uri(value, UriKind.Relative)).OriginalString + fragment;
        }
    }

    private static bool IsExternal(string uri) =>
        uri.StartsWith("//", StringComparison.Ordinal) || uri.Contains('\\') || Uri.TryCreate(uri, UriKind.Absolute, out _);

    [GeneratedRegex(@"\{StaticResource\s+(?<key>[^}\s]+)\s*\}")]
    private static partial Regex StaticResourceRegex();
}
