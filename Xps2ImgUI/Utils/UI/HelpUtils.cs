using System.Linq;
using System.Windows.Forms;

namespace Xps2ImgUI.Utils.UI
{
    public static partial class HelpUtils
    {
        public static void ShowHelpTableOfContents() =>
            ShowHelpTopic(HelpTopicContents);

        public static void ShowHelpTopic(string topic) =>
            Explorer.ShellExecute(HelpUrl + topic);

        public static void ShowReleases() =>
            Explorer.ShellExecute(ReleasesUrl);

        private static bool ShowPropertyHelp(string text, string fallbackTopicId = null)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            if (!PropertyToTopicMap.TryGetValue(text, out var topicId))
            {
                topicId = CategoryToTopicMap.FirstOrDefault(kvp => kvp.Key == text).Value ?? fallbackTopicId;

                if (topicId == null)
                {
                    return false;
                }
            }

            ShowHelpTopic(topicId);

            return true;
        }

        public static bool ShowPropertyHelp(PropertyGrid propertyGrid, string fallbackTopicId = null)
        {
            if (!propertyGrid.Focused)
            {
                return false;
            }

            var gridItem = propertyGrid.SelectedGridItem;

            return gridItem != null && ShowPropertyHelp(gridItem.IsCategory()
                       ? propertyGrid.GetCategoryName(gridItem)
                       : gridItem.PropertyDescriptor?.Name, fallbackTopicId);
        }
    }
}
