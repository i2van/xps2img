using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Xps2Img.Shared.CommandLine;

public static class IntervalUtils
{
    extension(IEnumerable<Interval>? intervals)
    {
        public string ToString(int minValue = Interval.MinValue)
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
    }

    extension(IEnumerable<Interval> intervals)
    {
        public int GetTotalLength() =>
            intervals.ToList().ToBitArray().GetCardinality();

        public void SetEndValue(int endValue)
        {
            foreach (var interval in intervals)
            {
                interval.SetEndValue(endValue);
            }
        }

        public bool Validate(int val) =>
            intervals.All(i => i.LessThan(val));

        public List<List<Interval>> SplitBy(int intervalsCount) =>
            SplitBy(intervals.ToList(), intervalsCount);

        internal IEnumerable<Interval> WhereParity() =>
            intervals.Where(i => i.HasParityValue);

        internal IEnumerable<Interval> WhereNonParity() =>
            intervals.Where(i => !i.HasParityValue);
    }

    extension(BitArray bits)
    {
        public List<Interval> FromBitArray()
        {
            var number = 1;
            return FromBitArray(bits, ref number, bits.Count + 1);
        }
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
                if (start is not null)
                {
                    intervals.Add(new Interval(start.Value, number - 1));
                    start = end = null;
                }
                continue;
            }

            // 1
            if (start is null)
            {
                start = number;
            }

            end = number;

            count--;
        }

        if (start is not null && end is not null)
        {
            intervals.Add(new Interval(start.Value, end.Value));
        }

        return intervals;
    }

    extension(List<Interval> intervals)
    {
        public BitArray ToBitArray()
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

        public List<Interval> Normalize() =>
            intervals.ToBitArray().FromBitArray();

        public List<List<Interval>> SplitBy(int intervalsCount)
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

                var splitInterval = FromBitArray(bits, ref lastIndex, intervalLength);

                // Trailing pages might be not selected, and empty interval means all pages.
                if (splitInterval.Count > 0)
                {
                    splitIntervals.Add(splitInterval);
                }
            }

            return splitIntervals;
        }
    }

    extension(ICollection bitArray)
    {
        private int GetCardinality()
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
