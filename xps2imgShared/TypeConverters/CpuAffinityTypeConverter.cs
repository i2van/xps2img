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
            if (!(value is IntPtr intPtrValue) || intPtrValue == IntPtr.Zero)
            {
                return Resources.Strings.Auto;
            }

            var intervalString = string.Empty;

            ForEachBit(intPtrValue, ConvertToString);

            return AdjustWithProcessors(Parse(intervalString).ToString(FirstProcessorIndex));

            void ConvertToString(int position) =>
                intervalString += (string.IsNullOrEmpty(intervalString) ? string.Empty : ",") + position;

            string AdjustWithProcessors(string intervals) =>
                $"{Invariant(intervals.StartsWith("-"), FirstProcessorIndex)}{intervals}{Invariant(intervals.EndsWith("-"), LastProcessorIndex)}";

            string Invariant(bool format, int number) =>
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

            var bitIndex = 0;
            var affinityMask = bitArray.Cast<bool>().TakeWhile(_ => bitIndex < 64).Aggregate(0L, (_, bit) => _ | ((bit ? 1L : 0L) << bitIndex++));

            var resultMask = affinityMask & CpuMask;

            return resultMask == 0 || resultMask == CpuMask ? (IntPtr?)null : new IntPtr(resultMask);

            void ValidateProperty(Func<string, bool> predicate) =>
                Validation.ValidateProperty(strValue, typeof(CpuAffinityValidator), predicate);

            void AdjustZeroBit() =>
                bitArray.Set(FirstProcessorIndex,
                    intervals.WhereParity().Any(i => i.Begin % 2 == 0) ||
                    intervals.WhereNonParity().Any(i => i.Begin == 0));
        }

        private static long CpuMask =>
            (1 << Environment.ProcessorCount) - 1;

        public static void ForEachBit(IntPtr intPtrValue, Action<int> hasBitInPosition)
        {
            var bits = (ulong)intPtrValue.ToInt64();

            var index = 0;

            do
            {
                if ((bits & 1L) != 0)
                {
                    hasBitInPosition(index);
                }

                index++;
            } while ((bits >>= 1) != 0);
        }

        private static List<Interval> Parse(string value)
        {
            var intervals = IntervalParser.Parse(value, FirstProcessorIndex);
            intervals.SetEndValue(LastProcessorIndex);
            return intervals;
        }
    }
}
