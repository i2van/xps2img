using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

using Xps2Img.Shared.CommandLine;

namespace Xps2Img.Shared.TypeConverters;

public sealed class ProcessPriorityClassTypeConverter : OptionsEnumConverter<ProcessPriorityClass>
{
    public const ProcessPriorityClass Auto = 0;

    private readonly object[] _allowedValues =
    {
        (int)Auto,
        ProcessPriorityClass.Idle,
        ProcessPriorityClass.BelowNormal,
        ProcessPriorityClass.Normal,
        ProcessPriorityClass.AboveNormal,
        ProcessPriorityClass.High
    };

    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) =>
        new StandardValuesCollection(_allowedValues);

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        value is not null && (ProcessPriorityClass)value == Auto
            ? Validation.GetAutoValue(culture)
            : base.ConvertTo(context, culture, value, destinationType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        Validation.IsAutoValue(value as string, culture)
            ? Auto
            : base.ConvertFrom(context, culture, value);
}
