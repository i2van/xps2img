using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

using Xps2Img.Shared.CommandLine;

namespace Xps2Img.Shared.TypeConverters
{
    public class ProcessorsNumberTypeConverter : TypeConverter
    {
        public const int AutoValue = 0;

        public static int[] Processors =>
            Enumerable.Range(0, Environment.ProcessorCount + 1).ToArray();

        private static bool IsProcessorsCountValid(int processorsNumber) =>
            processorsNumber > 0 && processorsNumber <= Environment.ProcessorCount;

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
            sourceType == typeof(string);

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            var strValue = value as string;

            return Validation.IsAutoValue(strValue)
                    ? AutoValue
                    : int.TryParse(strValue, out var processorsNumber) && IsProcessorsCountValid(processorsNumber)
                        ? processorsNumber
                        : AutoValue;
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (value is string)
            {
                return value.ToString();
            }

            var processorsNumber = (int)value;

            return IsProcessorsCountValid(processorsNumber)
                    ? value.ToString()
                    : Resources.Strings.Auto;
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) =>
            true;

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) =>
            true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) =>
            new StandardValuesCollection(Processors);
    }
}
