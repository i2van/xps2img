using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using TUnit.Assertions.Enums;

using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgTests;

public sealed partial class HelpUtilsTests
{
    // Check boxes cannot have invalid value.
    [Test]
    [Arguments(typeof(UIOptions))]
    [Arguments(typeof(Preferences))]
    public async Task GetPropertyTopic_IsKnownForPropertiesWithValidation(Type type)
    {
        string[] withoutTopic =
        [
            .. TypeDescriptor.GetProperties(type)
                .Cast<PropertyDescriptor>()
                .Where(static p => p.IsBrowsable && p.PropertyType != typeof(bool))
                .Select(static p => p.Name)
                .Where(static name => HelpUtils.GetPropertyTopic(name) is null)
        ];

        await Assert.That(withoutTopic).IsEmpty();
    }

    [Test]
    public async Task GetPropertyTopic_IsNullForUnknownProperty()
    {
        await Assert.That(HelpUtils.GetPropertyTopic("Unknown")).IsNull();
        await Assert.That(HelpUtils.GetPropertyTopic(null)).IsNull();
    }

    [Test]
    public async Task HelpTopics_ExistInReadme()
    {
        string[] topics =
        [
            HelpUtils.HelpTopicPreferences,
            HelpUtils.HelpTopicOptions,
            .. HelpUtils.CategoryToTopicMap.Values,
            .. HelpUtils.PropertyToTopicMap.Values
        ];

        await Assert.That(topics.Except(GetHeadingAnchors("README.md"))).IsEmpty();
    }

    [Test]
    public async Task UkrainianReadme_HasEnglishHeadingAnchors()
    {
        string[] anchors = [.. ExplicitAnchorRegex().Matches(ReadReadme("README.uk.md")).Select(static m => m.Groups["anchor"].Value)];

        await Assert.That(anchors).IsEquivalentTo(GetHeadingAnchors("README.md"), CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("README.md")]
    [Arguments("README.uk.md")]
    public async Task Readme_LinksAreValid(string fileName)
    {
        var links = LinkRegex().Matches(ReadReadme(fileName)).Select(static m => m.Groups["anchor"].Value);

        await Assert.That(links.Except(GetHeadingAnchors("README.md"))).IsEmpty();
    }

    [Test]
    [Arguments("en-US", "https://github.com/i2van/xps2img#")]
    [Arguments("uk-UA", "https://github.com/i2van/xps2img/blob/main/README.uk.md#")]
    public async Task HelpUrl_DependsOnLanguage(string culture, string expectedUrl)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

        await Assert.That(Xps2ImgUI.Resources.Strings.HelpUrl).IsEqualTo(expectedUrl);
    }

    [GeneratedRegex(@"^#+ (?<text>.+?)\r?$", RegexOptions.Multiline)]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"^#+ <a id=""(?<anchor>[^""]+)""></a>", RegexOptions.Multiline)]
    private static partial Regex ExplicitAnchorRegex();

    [GeneratedRegex(@"\]\(#(?<anchor>[^)]+)\)")]
    private static partial Regex LinkRegex();

    private static string ReadReadme(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Help", fileName));

    // GitHub suffixes duplicate heading anchors.
    private static string[] GetHeadingAnchors(string fileName) =>
    [
        .. HeadingRegex().Matches(ReadReadme(fileName))
            .Select(static m => m.Groups["text"].Value.ToLowerInvariant().Replace(' ', '-'))
            .Select(static (anchor, index) => new HeadingAnchor(anchor, index))
            .GroupBy(static a => a.Anchor)
            .SelectMany(static g => g.Select(static (a, n) => a with { Anchor = n == 0 ? a.Anchor : $"{a.Anchor}-{n}" }))
            .OrderBy(static a => a.Index)
            .Select(static a => a.Anchor)
    ];

    private readonly record struct HeadingAnchor(string Anchor, int Index);
}
