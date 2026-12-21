using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

using CommandLine.Utils;

using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Controls.PropertyGridEx
{
    public partial class PropertyGridEx
    {
        private static readonly Point InvalidPosition  = new Point(int.MinValue, int.MinValue);
        private static readonly Point NegativePosition = new Point(-1, -1);

        private const string ResetItemName    = "PropertyGrid_ResetMenuItem";
        private const string ResetAllItemName = "PropertyGrid_ResetAllMenuItem";

        private const string ResetItemKey     = "PropertyGrid_ResetItem";
        private const string ResetAllItemKey  = "PropertyGrid_ResetAllItem";

        private const string CategorizedKey  = "PropertyGrid_Categorized";
        private const string AlphabeticalKey = "PropertyGrid_Alphabetical";

        private const string ResetTextKeyFormat    = "PropertyGrid_Reset{0}_{1}";
        private const string ResetAllTextKeyFormat = "PropertyGrid_ResetAll{0}";

        private static string ResetItemText =>
            GetLocalizedString(ResetItemKey, "Reset {0}");

        private static string ResetAllItemText =>
            GetLocalizedString(ResetAllItemKey, "&Reset {0}");

        private static string GetLocalizedString(string key, string defaultValue)
        {
            if(ResourceManager == null)
            {
                return defaultValue;
            }

            var localizedString = ResourceManager.GetString(key);

            return string.IsNullOrEmpty(localizedString) ? defaultValue : localizedString;
        }

        private void CleanupContextMenuStrip()
        {
            var contextMenuStrip = base.ContextMenuStrip;

            if (contextMenuStrip == null)
            {
                return;
            }

            base.ContextMenuStrip = null;
        }

        private static ToolStripItem CreateContextMenuItem(string name, EventHandler eventHandler)
        {
            var menuItem = new ToolStripMenuItem(name) { Name = name };

            if (eventHandler != null)
            {
                menuItem.Click += eventHandler;
            }

            return menuItem;
        }

        private IEnumerable<GridItem> GetContextMenuGridItems(bool isContextMenuKeyboardOpened)
        {
            if (SelectedGridItem != null && (isContextMenuKeyboardOpened || IsSelectedGridItemUnderCursor()))
            {
                yield return SelectedGridItem;
                yield break;
            }

            foreach(var gridItem in this.FindGridItems(g => g.IsCategory()))
            {
                yield return gridItem;
            }
        }

        private ContextMenuStrip CreateContextMenuStrip(bool isContextMenuKeyboardOpened)
        {
            CleanupContextMenuStrip();

            var contextMenuGridItems = GetContextMenuGridItems(isContextMenuKeyboardOpened).ToArray();
            var contextMenuStrip = new ContextMenuStrip { RenderMode = ContextMenuStripRenderMode };
            
            var menuItems = new List<ToolStripItem>();

            foreach (var gridItem in contextMenuGridItems)
            {
                var gridItemClosure = gridItem;
                var resetMenuItem = CreateContextMenuItem(ResetItemName, delegate { ResetMenuItemClickFor(gridItemClosure); });

                SetupResetMenuItem(gridItem, resetMenuItem);

                menuItems.Add(resetMenuItem);

                contextMenuStrip.Items.Add(resetMenuItem);
            }

            var resetAllMenuItem = CreateContextMenuItem(ResetAllItemName, delegate { ResetAll(); });
            SetupResetMenuItem(null, resetAllMenuItem);

            var isGridContextMenu = contextMenuGridItems.Length > 1 || !contextMenuGridItems.Contains(SelectedGridItem);
            if (isGridContextMenu)
            {
                if (contextMenuGridItems.Any())
                {
                    contextMenuStrip.Items.Add("-");
                }

                resetAllMenuItem.Enabled = HasSelectedObject && !ReadOnly && IsResetAllEnabled();

                contextMenuStrip.Items.Add(resetAllMenuItem);
            }

            var i = 0;
            foreach (var text in new HotKeyAssigner().AssignHotKeysFor(menuItems.Select(m => m.Text), isGridContextMenu ? resetAllMenuItem.Text : string.Empty))
            {
                menuItems[i++].Text = text;
            }

            contextMenuStrip.Renderer = ToolStripRenderer;

            return contextMenuStrip;
        }

        private void SetupResetMenuItem(GridItem gridItem, ToolStripItem resetMenuItem)
        {
            if (gridItem == null)
            {
                resetMenuItem.Text = GetResetAllText();
                return;
            }

            var label = (gridItem.Label ?? string.Empty).Trim();
            var text = label;

            var propertyDescriptor = gridItem.PropertyDescriptor;
            var hasPropertyDescriptor = propertyDescriptor != null;

            if (gridItem.IsCategory() && ResetGroupCallback != null)
            {
                label = this.GetCategoryName(gridItem) ?? label;
            }

            resetMenuItem.Text = string.Format(ResetItemText, GetResetText(hasPropertyDescriptor ? propertyDescriptor.Name : label + "Category", text));

            resetMenuItem.Enabled = !ReadOnly && (
                hasPropertyDescriptor
                    ? HasSelectedObject && propertyDescriptor.CanResetValue(SelectedObject)
                    : ResetGroupCallback?.Invoke(label, true) == true);
        }

        public string GetResetCategoryText(string categoryName, string categoryLabel) =>
            string.Format(ResetItemText, GetResetText(categoryName + "Category", categoryLabel));

        public string GetResetAllText() =>
            string.Format(ResetAllItemText,
                          HasSelectedObject
                              ? GetLocalizedString(string.Format(ResetAllTextKeyFormat, SelectedObject.GetType().Name), string.Empty)
                              : string.Empty);

        private bool IsCategorized =>
            PropertySort is PropertySort.Categorized or PropertySort.CategorizedAlphabetical;

        // Reset drop-down mirrors the grid context menu: category resets (categorized view only), separator, reset all.
        public ToolStripButtonItem[] CreateResetToolStripButtonItems(IEnumerable<ToolStripButtonItem> resetCategoryItems) =>
            [.. resetCategoryItems, new ToolStripButtonItem(), new ToolStripButtonItem(GetResetAllText, delegate { ResetAll(); })];

        public void UpdateResetToolStripSplitButton(ToolStripSplitButton resetToolStripSplitButton)
        {
            var items = resetToolStripSplitButton.DropDownItems;
            var resetAllIndex = items.Count - 1;
            var isCategorized = IsCategorized;

            for (var i = 0; i < resetAllIndex; i++)
            {
                items[i].Visible = isCategorized;
            }

            items[resetAllIndex].Enabled = HasSelectedObject && !ReadOnly && IsResetAllEnabled();
        }

        private static readonly string[] CulturesToSkipLowerStripMenuText = { "English" };

        private string GetResetText(string propertyName, string text)
        {
            var str = GetLocalizedString(string.Format(ResetTextKeyFormat, SelectedObject.GetType().Name, propertyName), text);
            return str != text ? str : LowerStripMenuText(str);
        }

        private static string LowerStripMenuText(string text)
        {
            var englishCultureName = Thread.CurrentThread.CurrentUICulture.EnglishName;

            if (string.IsNullOrEmpty(text) || CulturesToSkipLowerStripMenuText.Any(englishCultureName.StartsWith) || string.IsNullOrEmpty(englishCultureName))
            {
                return text;
            }

            var stringBuilder = new StringBuilder(text.Length);

            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];
                var chPrev = i != 0 ? text[i - 1] : char.MinValue;
                var chNext = i < text.Length - 1 ? text[i + 1] : char.MinValue;
                stringBuilder.Append(char.IsUpper(ch) && (char.IsWhiteSpace(chNext) || char.IsUpper(chNext) || char.IsUpper(chPrev)) ? ch : char.ToLower(ch));
            }

            return stringBuilder.ToString();
        }

        private void ResetMenuItemClickFor(GridItem gridItem)
        {
            if (!gridItem.HasPropertyDescriptor())
            {
                ResetGroupCallback?.Invoke(gridItem.Label, false);
                return;
            }

            var propertyDescriptor = gridItem.PropertyDescriptor;

            if (propertyDescriptor == null)
            {
                return;
            }

            var oldValue = propertyDescriptor.GetValue(SelectedObject);

            var propertyInfo = propertyDescriptor.ComponentType.GetProperty(propertyDescriptor.Name);

            ReflectionUtils.SetDefaultValue(SelectedObject, propertyInfo);

            Refresh();

            OnPropertyValueChanged(new PropertyValueChangedEventArgs(gridItem, oldValue));
        }

        private bool IsSelectedGridItemUnderCursor(Point? screenPoint = null)
        {
            var point = screenPoint ?? _propertyGridView.PointToClient(Cursor.Position);

            point = (Point)_propertyGridViewFindPositionMethodInfo.Invoke(_propertyGridView, new object[] { point.X, point.Y });
            if (point == InvalidPosition)
            {
                return false;
            }

            var gridEntry = _propertyGridViewGetGridEntryFromRowMethodInfo.Invoke(_propertyGridView, new object[] { point.Y });

            return ReferenceEquals(SelectedGridItem, gridEntry);
        }
    }
}
