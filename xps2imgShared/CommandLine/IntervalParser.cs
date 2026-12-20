using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

using PerCederberg.Grammatica.Runtime;

using CommandLine.Validation;

using GeneratedIntervalParser = Xps2Img.Shared.CommandLine.Generated.IntervalParser;

namespace Xps2Img.Shared.CommandLine
{
    public static class IntervalParser
    {
        public static List<Interval> Parse(string intervalString, int minValue = Interval.MinValue, int maxValue = Interval.MaxValue)
        {
            if (intervalString == null || string.IsNullOrEmpty(intervalString.Trim()))
            {
                return new List<Interval> { new Interval(minValue, minValue: minValue) };
            }

            return Optimize(Parse().ToList(), minValue);

            IEnumerable<Interval> Parse()
            {
                var root = GetRootNode();

                for (var i = 0; i < root.GetChildCount(); i++)
                {
                    var node = root.GetChildAt(i);

                    // ReSharper disable once SwitchStatementMissingSomeCases
                    switch (node.Name)
                    {
                        case "ParityInterval":
                            yield return new Interval(-GetNumberImage(0, 1));
                            break;
                        case "StartInterval":
                            yield return new Interval(minValue, GetNumberImage(1));
                            break;
                        case "Interval":
                            yield return new Interval(GetNumberImage(0), GetNumberImage(2));
                            break;
                        case "EndInterval":
                            yield return new Interval(GetNumberImage(0), maxValue);
                            break;
                        case "Number":
                            yield return new Interval(GetNumberImage());
                            break;
                    }

                    int GetNumberImage(int? index = null, int? overrideMinValue = null)
                    {
                        var token = index.HasValue ? (Token) node.GetChildAt(index.Value) : (Token) node;

                        return int.TryParse(token.Image, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intValue) && intValue >= (overrideMinValue ?? minValue) && intValue <= maxValue
                                 ? intValue
                                 : throw new ValidationException(FormatErrorMessage(token.StartColumn));
                    }
                }

                Node GetRootNode()
                {
                    try
                    {
                        var parser = new GeneratedIntervalParser(new StringReader(intervalString));
                        return parser.Parse();
                    }
                    catch (ParserLogException e)
                    {
                        throw new ValidationException(GetErrorMessage(), e);

                        string GetErrorMessage() =>
                            e.GetErrorCount() == 0
                                ? e.Message
                                : FormatErrorMessage(e.GetError(0).Column);
                    }
                }

                string FormatErrorMessage(int column = 1)
                {
                    if (column > intervalString.Length)
                    {
                        column = intervalString.Length;
                    }

                    var message = intervalString.Insert(Math.Max(1, column) - 1, ">>>");

                    const int maxWidth = 40;
                    if (column > maxWidth)
                    {
                        message = "..." + message.Substring(Math.Max(0, column - maxWidth / 2));
                    }

                    return $"{Resources.Strings.ValueIsNotValidGeneric}.\n\n{message}";
                }
            }
        }

        private static List<Interval> Optimize(IList<Interval> intervals, int minValue = Interval.MinValue)
        {
            var intervalsOptimized = new List<Interval>();

            var realIntervals = intervals.WhereNonParity().ToList();

            for (var i = 0; i < realIntervals.Count;)
            {
                var x = realIntervals[i];

                var xRemoved = false;

                for (var j = i + 1; j < realIntervals.Count; j++)
                {
                    var y = realIntervals[j];

                    if (
                        Inside(x, y) || Inside(y, x) ||
                        Less(x, y) || Less(y, x) ||
                        More(x, y) || More(y, x)
                    )
                    {
                        xRemoved = true;
                        realIntervals.RemoveAt(i);
                        realIntervals.RemoveAt(i > j ? j : j - 1);
                        break;
                    }
                }

                if (!xRemoved)
                {
                    intervalsOptimized.Add(x);
                    i++;
                }
            }

            intervalsOptimized.Sort((x, y) => x.Begin < y.Begin ? -1 : 1);

            var parityIntervals = intervals.WhereParity().Select(interval => -interval.Begin).ToList();

            return GetCommonDividers(parityIntervals).Select(i => new Interval(-i)).Concat(intervalsOptimized).ToList();

            bool Inside(Interval x, Interval y)
            {
                if (x.Begin >= y.Begin && x.End <= y.End)
                {
                    realIntervals.Add(y);
                    return true;
                }

                return false;
            }

            bool Less(Interval x, Interval y)
            {
                if (x.Begin <= y.Begin && x.End >= y.Begin && x.End <= y.End || x.End + 1 == y.Begin && x.Begin <= y.Begin)
                {
                    realIntervals.Add(new Interval(x.Begin, y.End, minValue));
                    return true;
                }

                return false;
            }

            bool More(Interval x, Interval y)
            {
                if (x.End >= y.End && x.Begin >= y.Begin && x.Begin <= y.End)
                {
                    realIntervals.Add(new Interval(y.Begin, x.End, minValue));
                    return true;
                }

                return false;
            }

            List<int> GetCommonDividers(List<int> numbers)
            {
                return numbers.Count <= 1
                         ? numbers
                         : GetAll().ToList();

                IEnumerable<int> GetAll()
                {
                    numbers.Sort();

                    yield return numbers.First();

                    for (var i = 1; i < numbers.Count; i++)
                    {
                        var deleted = false;

                        var number = numbers[i];
                        for (var j = 0; j < i; j++)
                        {
                            var divider = numbers[j];
                            if (divider > 1 && number % divider == 0)
                            {
                                deleted = true;
                                break;
                            }
                        }

                        if (!deleted)
                        {
                            yield return number;
                        }
                    }
                }
            }
        }
    }
}
