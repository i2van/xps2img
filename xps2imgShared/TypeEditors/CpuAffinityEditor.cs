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

        protected CpuAffinityEditor() =>
            _items = NewItems();

        protected override object DefaultValue => null;

        protected override object Value
        {
            set => _items = ParseValue((IntPtr?)value);
            get => _typeConverter.ConvertFromInvariantString(
                        ListItems.All(x => x.Checked)
                            ? (string)DefaultValue
                            : ListItems.All(x => !x.Checked)
                                ? NewItems().ElementAt(0).ToString()
                                : ListItems.Aggregate(string.Empty, (s, x) => x.Checked ? s + (string.IsNullOrEmpty(s) ? string.Empty : ",") + x.Item : s));
        }

        private static IEnumerable<ListItem> ParseValue(IntPtr? value)
        {
            if (!value.HasValue || value.Value == IntPtr.Zero)
            {
                return NewItems();
            }

            var listItems = NewItems(false).ToList();

            CpuAffinityTypeConverter.ForEachBit(value.Value, SetBit);

            return listItems;

            void SetBit(int position)
            {
                if (position < listItems.Count)
                {
                    listItems[position].Checked = true;
                }
            }
        }

        private IEnumerable<ListItem> _items;

        protected override IEnumerable<ListItem> ListItems
        {
            set => _items = value;
            get => _items;
        }
    }
}
