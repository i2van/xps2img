using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using TUnit.Assertions.Enums;

using Xps2Img.Shared.CommandLine;

namespace Xps2ImgTests;

public sealed class IntervalsUnitTest
{
    [Test]
    public async Task Intervals_Split_Succeeded()
    {
        await IntervalsSplitByAndAssert(new[] { new Interval(211, 413) }, 4,
                                        new List<Interval> { new Interval(211, 260) }, new List<Interval> { new Interval(261, 311) }, new List<Interval> { new Interval(312, 362) }, new List<Interval> { new Interval(363, 413) });
        await IntervalsSplitByAndAssert(new[] { new Interval(50, 100), new Interval(150, 201) }, 4,
                                        new List<Interval> { new Interval(50, 74) }, new List<Interval> { new Interval(75, 100) }, new List<Interval> { new Interval(150, 175) }, new List<Interval> { new Interval(176, 201) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 101) }, 2,
                                        new List<Interval> { new Interval(1, 50) }, new List<Interval> { new Interval(51, 101) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 100) }, 2,
                                        new List<Interval> { new Interval(1, 50) }, new List<Interval> { new Interval(51, 100) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 2), new Interval(4, 100), new Interval(101, 103) }, 2,
                                        new List<Interval> { new Interval(1, 2), new Interval(4, 52) }, new List<Interval> { new Interval(53, 103) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1) }, 1,
                                        new List<Interval> { new Interval(1) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1) }, 4,
                                        new List<Interval> { new Interval(1) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 6) }, 4,
                                        new List<Interval> { new Interval(1) }, new List<Interval> { new Interval(2) }, new List<Interval> { new Interval(3, 4) }, new List<Interval> { new Interval(5, 6) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 8) }, 4,
                                        new List<Interval> { new Interval(1, 2) }, new List<Interval> { new Interval(3, 4) }, new List<Interval> { new Interval(5, 6) }, new List<Interval> { new Interval(7, 8) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 9) }, 4,
                                        new List<Interval> { new Interval(1, 2) }, new List<Interval> { new Interval(3, 4) }, new List<Interval> { new Interval(5, 6) }, new List<Interval> { new Interval(7, 9) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 9) }, 3,
                                        new List<Interval> { new Interval(1, 3) }, new List<Interval> { new Interval(4, 6) }, new List<Interval> { new Interval(7, 9) });
        await IntervalsSplitByAndAssert(new[] { new Interval(7, 9) }, 4,
                                        new List<Interval> { new Interval(7) }, new List<Interval> { new Interval(8) }, new List<Interval> { new Interval(9) });
        await IntervalsSplitByAndAssert(new[] { new Interval(7) }, 4,
                                        new List<Interval> { new Interval(7) });
        await IntervalsSplitByAndAssert(new[] { new Interval(1, 101) }, 0,
                                        new List<Interval> { new Interval(1, 101) });
    }

    [Test]
    [Arguments("2*", 3, 2, "2")]
    [Arguments("2*", 5, 8, "2|4")]
    [Arguments("2*", 7, 2, "2|4,6")]
    public async Task Intervals_Split_HasNoEmptyIntervals(string pages, int pageCount, int splitBy, string expectedPages)
    {
        var intervals = IntervalParser.Parse(pages);
        intervals.SetEndValue(pageCount);

        await Assert.That(string.Join('|', intervals.SplitBy(splitBy).ConvertAll(static i => IntervalUtils.ToString(i)))).IsEqualTo(expectedPages);
    }

    [Test]
    [Arguments("1-", 15, 8, 15)]
    [Arguments("1-", 500, 256, 500)]
    [Arguments("1-", 1000, 256, 1000)]
    [Arguments("2*", 500, 64, 250)]
    [Arguments("3*", 47, 8, 15)]
    [Arguments("1-10,21-25", 100, 8, 15)]
    public async Task Intervals_Split_IsEven(string pages, int pageCount, int splitBy, int expectedPageCount)
    {
        var intervals = IntervalParser.Parse(pages);
        intervals.SetEndValue(pageCount);

        var lengths = intervals.SplitBy(splitBy).ConvertAll(static i => i.GetTotalLength());

        await Assert.That(lengths.Count).IsEqualTo(splitBy);
        await Assert.That(lengths.Sum()).IsEqualTo(expectedPageCount);
        await Assert.That(lengths.Max() - lengths.Min()).IsLessThanOrEqualTo(1);
    }

    [Test]
    [Arguments(0, 1)]
    [Arguments(3, 3)]
    public async Task ProcessorsNumber_Auto_UsesSelectedProcessors(int processorsNumber, int expectedProcessorsNumber) =>
        await Assert.That(new Options { ProcessorsNumber = processorsNumber, CpuAffinity = [0] }.SafeProcessorsNumber).IsEqualTo(expectedProcessorsNumber);

    [Test]
    public async Task Intervals_FromBitArray_Succeeded()
    {
        await IntervalsFromBitArrayAndAssert(new[] {new Interval(2), new Interval(8), new Interval(10, 13)},
                                             false, false, true, false, false, false, false, false, true, false, true, true, true, true);

        await IntervalsFromBitArrayAndAssert(new[] { new Interval(1, 8) }, 
                                             true, true, true, true, true, true, true, true, true);

        await IntervalsFromBitArrayAndAssert(new[] { new Interval(8) },
                                             true, false, false, false, false, false, false, false, true);

        await IntervalsFromBitArrayAndAssert(new[] { new Interval(9) },
                                             true, false, false, false, false, false, false, false, false, true);

        await IntervalsFromBitArrayAndAssert(new Interval[0],
                                             false, false, false, false, false, false, false, false, false);
    }

    [Test]
    public async Task Parse_ToFrom_Succeeded()
    {
        var intervals = IntervalParser.Parse("-2,5,3*,13-");
        intervals.SetEndValue(22);

        await Assert.That(IntervalUtils.ToString(intervals.ToBitArray().FromBitArray())).IsEqualTo("-3,5,6,9,12-22");
    }

    private static async Task IntervalsSplitByAndAssert(IEnumerable<Interval> intervals, int splitBy, params List<Interval>[] expectedIntervals)
    {
        var intervalSplit = intervals.SplitBy(splitBy);
        await Assert.That(intervalSplit.Count).IsEqualTo(expectedIntervals.Length);

        for (var i = 0; i < expectedIntervals.Length; i++)
        {
            await Assert.That(intervalSplit[i]).IsEquivalentTo(expectedIntervals[i], CollectionOrdering.Matching);
        }
    }

    private static async Task IntervalsFromBitArrayAndAssert(IEnumerable<Interval> expectedIntervals, params bool[] boolBits)
    {
        var intervals = new BitArray(boolBits).FromBitArray();
        await Assert.That(intervals).IsEquivalentTo(expectedIntervals, CollectionOrdering.Matching);
    }
}
