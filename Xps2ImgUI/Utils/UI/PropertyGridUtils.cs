using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

using Xps2ImgUI.Controls.PropertyGridEx;

namespace Xps2ImgUI.Utils.UI
{
    public static class PropertyGridUtils
    {
        // http://www.vb-helper.com/howto_net_select_propertygrid_item2.html

        public static GridItem GetParentGridItem(this PropertyGrid propertyGrid)
        {
            var gridItem = propertyGrid.SelectedGridItem;
            while (gridItem.Parent != null)
            {
                gridItem = gridItem.Parent;
            }
            return gridItem;
        }

        public static GridItem FindGridItem(this PropertyGrid propertyGrid, Func<GridItem, bool> findGridItem) =>
            FindGridItem(GetParentGridItem(propertyGrid), findGridItem);

        public static IEnumerable<GridItem> FindGridItems(this PropertyGrid propertyGrid, Func<GridItem, bool> findGridItem) =>
            FindGridItems(GetParentGridItem(propertyGrid), findGridItem);

        public static GridItem FindGridItem(this GridItem gridItem, Func<GridItem, bool> findGridItem) =>
            FindGridItems(gridItem, findGridItem).FirstOrDefault();

        public static IEnumerable<GridItem> FindGridItems(this GridItem gridItem, Func<GridItem, bool> findGridItem)
        {
            if (findGridItem(gridItem))
            {
                yield return gridItem;
            }

            foreach(GridItem g in gridItem.GridItems)
            {
                foreach(var gg in FindGridItems(g, findGridItem))
                {
                    yield return gg;
                }
            }
        }

        public static void SelectFirstGridItem(this PropertyGrid propertyGrid, bool focus = true, bool focusEdit = true)
        {
            var gridItem = GetParentGridItem(propertyGrid);
            if (IsEmpty())
            {
                return;
            }

            gridItem = gridItem.GridItems[0];
            if (IsEmpty())
            {
                return;
            }

            gridItem.Expanded = true;

            propertyGrid.SelectedGridItem = gridItem.GridItems[0];

            propertyGrid.FocusSelectedGridItem(focus, focusEdit);

            bool IsEmpty() => gridItem == null || gridItem.GridItems.Count == 0;
        }

        public static void SelectGridItem(this PropertyGrid propertyGrid, string labelOrPropertyName, bool searchByPropertyName = false, Func<GridItem, bool> searchFunc = null, bool focus = false, bool focusEdit = true)
        {
            var gridItem = FindGridItem(propertyGrid, searchFunc ?? FindByLabelOrPropertyName);

            if (gridItem == null)
            {
                return;
            }

            if (gridItem.Parent != null)
            {
                gridItem.Parent.Expanded = true;
            }

            propertyGrid.SelectedGridItem = gridItem;

            propertyGrid.FocusSelectedGridItem(focus, focusEdit);

            bool FindByLabelOrPropertyName(GridItem gi) =>
                searchByPropertyName
                    ? gi?.PropertyDescriptor?.Name == labelOrPropertyName
                    : gi.Label == labelOrPropertyName;

        }

        public static void FocusSelectedGridItem(this PropertyGrid propertyGrid, bool focus = true, bool focusEdit = true)
        {
            if (!focus)
            {
                return;
            }

            propertyGrid.Focus();
            propertyGrid.Select();

            if (focusEdit)
            {
                propertyGrid.BeginInvoke(new Action(SendTab));
                void SendTab()
                {
                    Application.DoEvents();
                    SendKeys.Send("{TAB}");
                }
            }
        }

        private static GridItem GetGridItem(PropertyGrid propertyGrid, GridItem gridItem) =>
            gridItem ?? propertyGrid?.SelectedGridItem;

        private static bool TestItemType(this PropertyGrid propertyGrid, GridItem gridItem, GridItemType gridItemType) =>
            GetGridItem(propertyGrid, gridItem).GridItemType == gridItemType;

        public static bool IsCategory(this GridItem gridItem) =>
            TestItemType(null, gridItem, GridItemType.Category);

        public static bool HasPropertyDescriptor(this PropertyGrid propertyGrid, GridItem gridItem = null) =>
            GetGridItem(propertyGrid, gridItem).PropertyDescriptor != null;

        public static bool HasPropertyDescriptor(this GridItem gridItem) =>
            HasPropertyDescriptor(null, gridItem);

        public static string GetCategoryName(this PropertyGrid propertyGrid, GridItem categoryGridItem = null)
        {
            var gridItem = GetGridItem(propertyGrid, categoryGridItem).FindGridItem(g => !g.IsCategory());
            var categoryAttribute = gridItem.PropertyDescriptor?.Attributes.OfType<CategoryAttribute>().FirstOrDefault();
            return categoryAttribute?.Category;
        }

        public static void AdjustHeight(this PropertyGridEx propertyGridEx, Form form, int rows)
        {
            Debug.Assert(form.AutoScaleMode == AutoScaleMode.Font);

            form.Shown += OnShown;

            void OnShown(object sender, EventArgs e)
            {
                form.Shown -= OnShown;
                form.Height = form.Height - propertyGridEx.PropertyViewHeight + rows * (form.Font.Height + 3) + 2;
            }
        }
    }
}
