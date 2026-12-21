using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Xps2Img.Shared.TypeConverters;

namespace Xps2Img.Shared.TypeEditors
{
    public class CpuAffinityEditor : CheckedListBoxEditor<string>
    {
        private readonly CpuAffinityTypeConverter _typeConverter = new CpuAffinityTypeConverter();

        private static IEnumerable<ListItem> NewItems(bool check = true) =>
            Enumerable
                .Range(CpuAffinityTypeConverter.FirstProcessorIndex, Environment.ProcessorCount)
                .Select(x => new ListItem { Item = x.ToString(CultureInfo.InvariantCulture), Checked = check });

        public CpuAffinityEditor() =>
            _items = NewItems();

        protected override object DefaultValue => null;

        protected override object Value
        {
            set => _items = ParseValue((int[])value);
            get => _typeConverter.ConvertFromInvariantString(
                        ListItems.All(static x => x.Checked)
                            ? (string)DefaultValue
                            : ListItems.All(static x => !x.Checked)
                                ? NewItems().ElementAt(0).ToString()
                                : ListItems.Aggregate(string.Empty, static (s, x) => x.Checked ? s + (string.IsNullOrEmpty(s) ? string.Empty : ",") + x.Item : s));
        }

        private static IEnumerable<ListItem> ParseValue(int[] value)
        {
            if (value is not { Length: > 0 })
            {
                return NewItems();
            }

            List<ListItem> listItems = [.. NewItems(false)];

            foreach (var position in value.Where(p => p < listItems.Count))
            {
                listItems[position].Checked = true;
            }

            return listItems;
        }

        private IEnumerable<ListItem> _items;

        protected override IEnumerable<ListItem> ListItems
        {
            set => _items = value;
            get => _items;
        }
    }
}