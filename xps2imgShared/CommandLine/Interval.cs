using System;
using System.Globalization;

namespace Xps2Img.Shared.CommandLine
{
    [Serializable]
    public class Interval : IEquatable<Interval>
    {
        public const int MinValue = 1;
        public const int MaxValue = 100000;

        public Interval(int point)
        {
            Begin = End = point;

            Normalize();
        }

        public Interval(int begin, int end = MaxValue, int minValue = MinValue, int maxValue = MaxValue)
        {
            ActualMinValue = minValue;
            ActualMaxValue = maxValue;

            Begin = begin;
            End = end;

            Normalize();
        }

        private void Normalize()
        {
            // Normalize.
            if (Begin > End)
            {
                var _ = End;
                End = Begin;
                Begin = _;
            }
        }

        private int ActualMinValue { get; }
        private int ActualMaxValue { get; set; }

        public int Begin { get; private set; }

        public int End { get; private set; }

        public bool HasParityValue =>
            Begin < 0;

        private bool HasOneValue =>
            Begin == End;

        private bool HasMinValue =>
            Begin == ActualMinValue;

        private bool HasMaxValue =>
            End == ActualMaxValue;

        private bool HasSequentialValues =>
            Begin == End - 1;

        public int Length
        {
            get
            {
                if (End >= MaxValue)
                {
                    throw new ArgumentException("Could not calculate sequence length: Interval.MaxValue has been found.");
                }
                return End - Begin + 1;
            }
        }

        public bool LessThan(int val) =>
            val >= Math.Abs(Begin) && (HasMaxValue || val >= End);

        internal void SetEndValue(int endValue)
        {
            if (Begin > endValue)
            {
                Begin = End = endValue;
            }

            if (End < 0 || End > endValue || Begin < 0)
            {
                End = endValue;
            }

            ActualMaxValue = endValue;
        }

        public bool Equals(Interval other) =>
            other?.Begin == Begin && other.End == End;

        public override bool Equals(object obj) =>
            obj == this || obj is Interval interval && Equals(interval);

        public override int GetHashCode() =>
            Begin * 31 + End;

        public override string ToString()
        {
            if (HasParityValue)
            {
                return $"{Invariant(-Begin)}*";
            }

            if (HasOneValue)
            {
                return $"{Invariant(Begin)}";
            }

            if (HasMaxValue)
            {
                return $"{Invariant(Begin)}-";
            }

            return HasMinValue
                     ? $"-{Invariant(End)}"
                     : HasSequentialValues ? $"{Invariant(Begin)},{Invariant(End)}" : $"{Invariant(Begin)}-{Invariant(End)}";

            string Invariant(int number) =>
                number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
