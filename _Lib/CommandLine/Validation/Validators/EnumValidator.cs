using System;
using System.Linq;

using CommandLine.Interfaces;

namespace CommandLine.Validation.Validators;

public sealed class EnumValidator : ValidatorBase
{
    public static IValidator? Create(object validation)
    {
        return validation is Type { BaseType.Name: "Enum" } type
                   ? new EnumValidator(type.UnderlyingSystemType)
                   : null;
    }

    private readonly string[] _names;

    public EnumValidator(Type enumType) =>
        _names = Array.ConvertAll(Enum.GetNames(enumType), x => x.ToLowerInvariant());

    protected override bool IsValid(string value) =>
        _names.Contains(value.ToLowerInvariant().Replace("\x20", string.Empty));

    protected override string Message =>
        Resources.Strings.Validation_EnumValidator;
}
