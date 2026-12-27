using System.Linq;
using System.Windows.Forms;

namespace Xps2ImgUI.Utils.UI;

internal static partial class HelpUtils
{
    public static void ShowHelpTableOfContents() =>
        ShowHelpTopic(HelpTopicContents);

    public static void ShowHelpTopic(string topic) =>
        Explorer.ShellExecute(Resources.Strings.HelpUrl + topic);

    public static void ShowReleases() =>
        Explorer.ShellExecute(ReleasesUrl);

    public static string? GetPropertyTopic(string? propertyName) =>
        propertyName is not null && PropertyToTopicMap.TryGetValue(propertyName, out var topicId)
            ? topicId
            : null;

    private static bool ShowPropertyHelp(string? text, string? fallbackTopicId = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var topicId = GetPropertyTopic(text) ?? CategoryToTopicMap.FirstOrDefault(kvp => kvp.Key == text).Value ?? fallbackTopicId;

        if (topicId is null)
        {
            return false;
        }

        ShowHelpTopic(topicId);

        return true;
    }

    public static bool ShowPropertyHelp(PropertyGrid propertyGrid, string? fallbackTopicId = null)
    {
        if (!propertyGrid.Focused)
        {
            return false;
        }

        var gridItem = propertyGrid.SelectedGridItem;

        return gridItem is not null && ShowPropertyHelp(gridItem.IsCategory()
                   ? propertyGrid.GetCategoryName(gridItem)
                   : gridItem.PropertyDescriptor?.Name, fallbackTopicId);
    }
}
