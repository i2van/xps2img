using System;

namespace Xps2Img.Shared.Attributes.Options;

[AttributeUsage(AttributeTargets.Property)]
public sealed class UnnamedOptionAttribute : BaseOptionAttribute
{
    public UnnamedOptionAttribute() :
        this(true)
    {
    }

    public UnnamedOptionAttribute(bool isRequired) :
        base(isRequired, null, false)
    {
    }
}
