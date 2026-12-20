using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

using Xps2Img.Shared.CommandLine;

namespace Xps2Img.Shared.TypeConverters
{
    // ReSharper disable once UnusedMember.Global
    public class IntervalTypeConverter : TypeConverter
    {
        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
            destinationType == typeof(string);

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
            CanConvertTo(destinationType)
                ? IntervalUtils.ToString((IEnumerable<Interval>)value)
                : null;

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
            sourceType == typeof(string);

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) =>
            value != null && CanConvertFrom(value.GetType())
                ? IntervalParser.Parse((string)value)
                : null;
    }
}