namespace Xps2Img.Shared.CommandLine.Validators;

public sealed class PagesValidator : IntervalValidator
{
    public PagesValidator() :
        base(1)
    {
    }
}
