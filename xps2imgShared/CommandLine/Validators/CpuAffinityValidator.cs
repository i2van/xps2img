namespace Xps2Img.Shared.CommandLine.Validators;

public sealed class CpuAffinityValidator : IntervalValidator
{
    public CpuAffinityValidator() :
        base(0)
    {
    }
}
