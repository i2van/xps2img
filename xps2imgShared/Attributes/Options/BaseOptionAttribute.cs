using System;
using System.ComponentModel;
using System.Reflection;

using CommandLine.Utils;

namespace Xps2Img.Shared.Attributes.Options;

[AttributeUsage(AttributeTargets.Property)]
public class BaseOptionAttribute : Attribute
{
    public string Name { get; set; }
    public bool AlwaysFormat { get; set; }

    public bool IsArgRequired { get; }
    public bool IsRequired { get; }
    public bool IsNamed { get; }
    public bool IsUnnamed { get; }
    public bool IsLongName { get; }

    private static readonly char[] ObligatoryMark = { '*' };

    // ReSharper disable once UnusedMember.Global
    public PropertyInfo PropertyInfo
    {
        get;

        set
        {
            field = value;
            if (!string.IsNullOrWhiteSpace(Name))
            {
                return;
            }

            Name = field.Name;

            var displayNameAttribute = field.FirstOrDefaultAttribute<DisplayNameAttribute>();
            if (displayNameAttribute is not null)
            {
                Name = displayNameAttribute.DisplayName.TrimEnd(ObligatoryMark);
                return;
            }

            var descriptionAttribute = field.FirstOrDefaultAttribute<DescriptionAttribute>();
            if (descriptionAttribute is not null)
            {
                Name = descriptionAttribute.Description;
            }
        }
    } = null!;

    public BaseOptionAttribute(bool isRequired, string? name, bool isArgRequired = true)
    {
        Name = name ?? string.Empty;
        IsRequired = isRequired;
        IsArgRequired = isArgRequired;
        IsUnnamed = string.IsNullOrWhiteSpace(Name);
        IsNamed = !IsUnnamed;
        IsLongName = IsNamed && Name.Length > 1;
    }
}
