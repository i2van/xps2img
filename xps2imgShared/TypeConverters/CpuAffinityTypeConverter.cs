using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.CommandLine.Validators;

namespace Xps2Img.Shared.TypeConverters
{
    public class CpuAffinityTypeConverter: TypeConverter
    {
        public const int FirstProcessorIndex = 0;

        private static int LastProcessorIndex =>
            Environment.ProcessorCount-1;

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
            sourceType == typeof(string);

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (value is not int[] { Length: > 0 } processors)
            {
                return Resources.Strings.Auto;
            }

            return AdjustWithProcessors(Parse(string.Join(",", processors.Select(static p => p.ToString(CultureInfo.InvariantCulture)))).ToString(FirstProcessorIndex));

            static string AdjustWithProcessors(string intervals) =>
                $"{Invariant(intervals.StartsWith('-'), FirstProcessorIndex)}{intervals}{Invariant(intervals.EndsWith('-'), LastProcessorIndex)}";

            static string Invariant(bool format, int number) =>
                format ? number.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            var strValue = value as string;

            if (string.IsNullOrEmpty(strValue) || Validation.IsAutoValue(strValue))
            {
                return null;
            }

            ValidateProperty(null);

            var intervals = Parse(strValue);
            var bitArray = intervals.ToBitArray();
            AdjustZeroBit();

            ValidateProperty(_ => bitArray.Length <= Environment.ProcessorCount);

            int[] processors = [.. Enumerable.Range(FirstProcessorIndex, bitArray.Length).Where(i => bitArray[i])];

            return processors.Length == 0 || processors.Length == Environment.ProcessorCount ? null : processors;

            void ValidateProperty(Func<string, bool> predicate) =>
                Validation.ValidateProperty(strValue, typeof(CpuAffinityValidator), predicate);

            void AdjustZeroBit() =>
                bitArray.Set(FirstProcessorIndex,
                    intervals.WhereParity().Any(static i => i.Begin % 2 == 0) ||
                    intervals.WhereNonParity().Any(static i => i.Begin == 0));
        }

        private static List<Interval> Parse(string value)
        {
            var intervals = IntervalParser.Parse(value, FirstProcessorIndex);
            intervals.SetEndValue(LastProcessorIndex);
            return intervals;
        }
    }
}