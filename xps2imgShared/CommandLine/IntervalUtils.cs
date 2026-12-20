using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Xps2Img.Shared.CommandLine
{
    public static class IntervalUtils
    {
        public static string ToString(this IEnumerable<Interval> intervals, int minValue = Interval.MinValue)
        {
            var sb = new StringBuilder(64);
            var first = true;
            foreach (var interval in intervals ?? new List<Interval>())
            {
                if (!first)
                {
                    sb.Append(',');
                }
                sb.Append(interval);
                first = false;
            }
            var result = sb.ToString();
            return result == minValue + "-" ? string.Empty : result;
        }

        public static int GetTotalLength(this IEnumerable<Interval> intervals) =>
            intervals.ToList().ToBitArray().GetCardinality();

        public static void SetEndValue(this IEnumerable<Interval> intervals, int endValue)
        {
            foreach (var interval in intervals)
            {
                interval.SetEndValue(endValue);
            }
        }

        public static bool Validate(this IEnumerable<Interval> intervals, int val) =>
            intervals.All(i => i.LessThan(val));

        public static List<Interval> FromBitArray(this BitArray bits)
        {
            var number = 1;
            return FromBitArray(bits, ref number, bits.Count + 1);
        }

        private static List<Interval> FromBitArray(BitArray bits, ref int number, int count)
        {
            var intervals = new List<Interval>();
            int? start = null;
            int? end = null;

            for (; number < bits.Length; number++)
            {
                if (count == 0)
                {
                    break;
                }

                // 0
                if (!bits[number])
                {
                    if (start != null)
                    {
                        intervals.Add(new Interval(start.Value, number - 1));
                        start = end = null;
                    }
                    continue;
                }

                // 1
                if (start == null)
                {
                    start = number;
                }

                end = number;

                count--;
            }

            if (start != null && end != null)
            {
                intervals.Add(new Interval(start.Value, end.Value));
            }

            return intervals;
        }

        public static BitArray ToBitArray(this List<Interval> intervals)
        {
            var bits = new BitArray(intervals.Max(i => i.End) + 1, false);

            foreach (var interval in intervals.WhereParity())
            {
                var begin = -interval.Begin;

                for (var i = begin; i < bits.Length; i += begin <= 1 ? 2 : begin)
                {
                    bits.Set(i, true);
                }
            }

            foreach (var interval in intervals.WhereNonParity())
            {
                for (var i = interval.Begin; i <= interval.End; i++)
                {
                    bits.Set(i, true);
                }
            }

            return bits;
        }

        public static List<Interval> Normalize(this List<Interval> intervals) =>
            intervals.ToBitArray().FromBitArray();

        public static List<List<Interval>> SplitBy(this IEnumerable<Interval> intervals, int intervalsCount) =>
            SplitBy(intervals.ToList(), intervalsCount);

        public static List<List<Interval>> SplitBy(this List<Interval> intervals, int intervalsCount)
        {
            if (intervalsCount <= 0)
            {
                return new List<List<Interval>> { intervals };
            }

            var bits = ToBitArray(intervals);

            var splitIntervals = new List<List<Interval>>();

            var lastIndex = 1;

            var intervalLength = intervals.GetTotalLength() / intervalsCount;

            if (intervalLength == 0)
            {
                intervalLength = 1;
            }

            while (lastIndex < bits.Length)
            {
                if (--intervalsCount == 0)
                {
                    intervalLength = bits.Length;
                }
                splitIntervals.Add(FromBitArray(bits, ref lastIndex, intervalLength));
            }

            return splitIntervals;
        }

        internal static IEnumerable<Interval> WhereParity(this IEnumerable<Interval> intervals) =>
            intervals.Where(i => i.HasParityValue);

        internal static IEnumerable<Interval> WhereNonParity(this IEnumerable<Interval> intervals) =>
            intervals.Where(i => !i.HasParityValue);

        private static int GetCardinality(this ICollection bitArray)
        {
            var integers = new int[(bitArray.Count >> 5) + 1];

            bitArray.CopyTo(integers, 0);

            // Fix for not truncated bits in last integer that may have been set to true with SetAll()
            integers[integers.Length - 1] &= ~(-1 << (bitArray.Count % 32));

            var count = 0;

            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < integers.Length; i++)
            {
                var c = integers[i];

                // http://graphics.stanford.edu/~seander/bithacks.html#CountBitsSetParallel
                unchecked
                {
                    c -= (c >> 1) & 0x55555555;
                    c = (c & 0x33333333) + ((c >> 2) & 0x33333333);
                    c = ((c + (c >> 4) & 0xF0F0F0F) * 0x1010101) >> 24;
                }

                count += c;
            }

            return count;
        }
    }
}