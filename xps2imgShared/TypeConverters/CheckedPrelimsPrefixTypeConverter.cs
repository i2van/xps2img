using System;
using System.ComponentModel;
using System.Globalization;

using Xps2Img.Shared.CommandLine;

namespace Xps2Img.Shared.TypeConverters
{
    public class CheckedPrelimsPrefixTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
            sourceType == typeof(string);

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            Validation.ValidateProperty(value, Options.ValidationExpressions.PrelimsPrefix);
            return value as string;
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) =>
            true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) =>
            new StandardValuesCollection(Options.Defaults.PrelimsPrefixValues);
    }
}
