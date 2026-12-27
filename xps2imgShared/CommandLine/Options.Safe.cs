using System;
using System.Collections.Generic;
using System.ComponentModel;

// ReSharper disable UnusedMember.Global

namespace Xps2Img.Shared.CommandLine;

// ReSharper disable once ClassNeverInstantiated.Global
public partial class Options
{
    [Browsable(false)]
    public List<Interval> SafePages =>
        Pages ?? new List<Interval> { new Interval(begin: 1) };

    [Browsable(false)]
    public int SafeProcessorsNumber =>
        ProcessorsNumber != Defaults.Processors
            ? ProcessorsNumber
            : CpuAffinity is { Length: > 0 }
                ? Math.Min(CpuAffinity.Length, Environment.ProcessorCount)
                : Environment.ProcessorCount;
}
