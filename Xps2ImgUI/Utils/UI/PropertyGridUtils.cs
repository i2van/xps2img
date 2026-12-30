using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

using Xps2ImgUI.Controls.PropertyGridEx;

namespace Xps2ImgUI.Utils.UI;

internal static class PropertyGridUtils
{
    extension(PropertyGrid propertyGrid)
    {
        // http://www.vb-helper.com/howto_net_select_propertygrid_item2.html

        private GridItem GetParentGridItem()
        {
            var gridItem = propertyGrid.SelectedGridItem!;
            while (gridItem.Parent is not null)
            {
                gridItem = gridItem.Parent;
            }
            return gridItem;
        }

        public GridItem? FindGridItem(Func<GridItem, bool> findGridItem) =>
            FindGridItem(GetParentGridItem(propertyGrid), findGridItem);

        public IEnumerable<GridItem> FindGridItems(Func<GridItem, bool> findGridItem) =>
            FindGridItems(GetParentGridItem(propertyGrid), findGridItem);

        public void SelectFirstGridItem(bool focus = true, bool focusEdit = true)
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

            bool IsEmpty() => gridItem is null or { GridItems.Count: 0 };
        }

        public void SelectGridItem(string labelOrPropertyName, bool searchByPropertyName = false, Func<GridItem, bool>? searchFunc = null, bool focus = false, bool focusEdit = true)
        {
            var gridItem = FindGridItem(propertyGrid, searchFunc ?? FindByLabelOrPropertyName);

            if (gridItem is null)
            {
                return;
            }

            if (gridItem.Parent is not null)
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

        private void FocusSelectedGridItem(bool focus = true, bool focusEdit = true)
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

        public string? GetCategoryName(GridItem? categoryGridItem = null)
        {
            var gridItem = GetGridItem(propertyGrid, categoryGridItem).FindGridItem(g => !g.IsCategory());
            var categoryAttribute = gridItem!.PropertyDescriptor?.Attributes.OfType<CategoryAttribute>().FirstOrDefault();
            return categoryAttribute?.Category;
        }
    }

    extension(PropertyGrid? propertyGrid)
    {
        private bool TestItemType(GridItem? gridItem, GridItemType gridItemType) =>
            GetGridItem(propertyGrid, gridItem).GridItemType == gridItemType;

        private bool HasPropertyDescriptor(GridItem? gridItem = null) =>
            GetGridItem(propertyGrid, gridItem).PropertyDescriptor is not null;
    }

    extension(GridItem gridItem)
    {
        private GridItem? FindGridItem(Func<GridItem, bool> findGridItem) =>
            FindGridItems(gridItem, findGridItem).FirstOrDefault();

        private IEnumerable<GridItem> FindGridItems(Func<GridItem, bool> findGridItem)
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

        public bool IsCategory() =>
            TestItemType(null, gridItem, GridItemType.Category);

        public bool HasPropertyDescriptor() =>
            HasPropertyDescriptor(null, gridItem);
    }

    private static GridItem GetGridItem(PropertyGrid? propertyGrid, GridItem? gridItem) =>
        (gridItem ?? propertyGrid?.SelectedGridItem)!;

    extension(PropertyGridEx propertyGridEx)
    {
        public void AdjustHeight(Form form, int rows)
        {
            Debug.Assert(form.AutoScaleMode == AutoScaleMode.Font);

            form.Shown += OnShown;

            void OnShown(object? sender, EventArgs e)
            {
                form.Shown -= OnShown;
                form.Height = propertyGridEx.GetFormHeight(form, rows);
            }
        }

        public int GetFormHeight(Form form, int rows) =>
            form.Height - propertyGridEx.PropertyViewHeight + rows * (form.Font.Height + 3) + 2;
    }
}
