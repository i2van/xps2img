using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

using Xps2Img.Shared.Attributes.Options;
using Xps2Img.Shared.Attributes.UI;
using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Utils;

namespace Xps2ImgUI.Attributes.OptionsHolder;

internal static class OptionsFormatter
{
    private readonly record struct OptionFormatInfo(string Short, string Long);

    public static string? GetOptionValue(bool exceptionIfNoRequired, bool includeFiltered, BaseOptionAttribute optionAttribute, object boundObject)
    {
        var propertyInfo = optionAttribute.PropertyInfo;

        TypeConverter? typeConverter = null;

        if (!optionAttribute.AlwaysFormat && !includeFiltered)
        {
            var dynamicPropertyFilterAttributes = Attribute.GetCustomAttributes(propertyInfo, typeof(DynamicPropertyFilterAttribute));

            // ReSharper disable once PossibleNullReferenceException
            if (dynamicPropertyFilterAttributes.Any() && !dynamicPropertyFilterAttributes.OfType<DynamicPropertyFilterAttribute>().Any(dynamicPropertyFilterAttribute => boundObject.GetType().GetProperty(dynamicPropertyFilterAttribute.PropertyName)!.GetValue(boundObject, null)!.Equals(dynamicPropertyFilterAttribute.ShowOn)))
            {
                return null;
            }
        }

        var typeConverterAttribute = (TypeConverterAttribute?)Attribute.GetCustomAttribute(propertyInfo, typeof(TypeConverterAttribute));
        if (typeConverterAttribute is not null)
        {
            var converterType = Type.GetType(typeConverterAttribute.ConverterTypeName);
            if (converterType is not null)
            {
                typeConverter = (TypeConverter?)Activator.CreateInstance(converterType);
            }
        }

        if (typeConverter is null)
        {
            typeConverter = TypeDescriptor.GetConverter(propertyInfo.GetType());
        }

        var value = propertyInfo.GetValue(boundObject, null);
        if (value is bool b)
        {
            return b ? string.Empty : null;
        }

        var defaultAttribute = propertyInfo.GetCustomAttributes(true).OfType<DefaultValueAttribute>().FirstOrDefault();
        if (defaultAttribute is not null && Equals(defaultAttribute.Value is string stringAttributeValue && !(value is string) ? typeConverter.ConvertFromInvariantString(stringAttributeValue) : defaultAttribute.Value, value))
        {
            return null;
        }

        var optionValue = typeConverter.ConvertToInvariantString(value);

        // Relative path starting with dash would be parsed as an option.
        if (optionAttribute.IsUnnamed && optionValue?.StartsWith('-') == true)
        {
            optionValue = @".\" + optionValue;
        }

        var formattedValue = FormatOptionValue(optionValue);

        if (string.IsNullOrEmpty(formattedValue))
        {
            if (optionAttribute.IsRequired)
            {
                if (exceptionIfNoRequired)
                {
                    throw new Exception($"{optionAttribute.Name} is required.");
                }
                return string.Empty;
            }

            return null;
        }

        return formattedValue;
    }

    private static readonly char[] PathSeparators = { '\\', '/' };
    private static readonly char[] EscapeSymbols  = { StringUtils.SpaceChar, '\t', '\'', '&', '^', '(', ')', '|', '<', '>' }; // Including cmd.exe special characters.

    public static bool ShouldQuote(string value) =>
        value.IndexOfAny(EscapeSymbols) != -1;

    private static string FormatOptionValue(string? optionValue)
    {
        if(string.IsNullOrEmpty(optionValue))
        {
            return string.Empty;
        }

        if (optionValue == Options.Names.Empty)
        {
            return optionValue;
        }

        optionValue = optionValue.Trim('"');

        // Leading separators are significant (UNC and rooted paths), trailing backslash would escape closing quote.
        var trimmedValue = optionValue.TrimEnd(PathSeparators);
        if (trimmedValue.Length > 0)
        {
            optionValue = trimmedValue;
        }

        return ShouldQuote(optionValue)
                ? $"\"{optionValue}\""
                : optionValue;
    }

    private static string FormatOption(bool exceptionIfNoRequired, bool includeFiltered, object boundObject, BaseOptionAttribute optionAttribute, OptionFormatInfo optionFormatInfo)
    {
        var strValue = GetOptionValue(exceptionIfNoRequired, includeFiltered, optionAttribute, boundObject);

        if (strValue is null)
        {
            return string.Empty;
        }

        if (optionAttribute.IsUnnamed)
        {
            return strValue;
        }

        var option = string.Format(
                        optionAttribute.IsLongName ? optionFormatInfo.Long : optionFormatInfo.Short,
                        optionAttribute.Name, strValue);

        // Flags have no value, so remove value separator.
        return strValue.Length == 0 ? option.TrimEnd('\x20', '=') : option;
    }

    private static readonly OptionFormatInfo CurrentOptionFormatInfo = new OptionFormatInfo("-{0} {1}", "--{0}={1}");

    public static string FormatCommandLine(bool exceptionIfNoRequired, bool includeFiltered, object optionsObject, IEnumerable<BaseOptionAttribute> optionAttributes, string[]? optionsToExclude)
    {
        BaseOptionAttribute[] attributes = [.. optionAttributes];

        string[] options =
        [
            .. attributes.Select(o => optionsToExclude?.Contains(o.Name) == true
                                        ? string.Empty
                                        : FormatOption(exceptionIfNoRequired, includeFiltered, optionsObject, o, CurrentOptionFormatInfo))
        ];

        // Unnamed options are positional: keep place of the missing one if it is followed by another.
        var hasNextUnnamed = false;
        for (var i = attributes.Length - 1; i >= 0; i--)
        {
            if (!attributes[i].IsUnnamed)
            {
                continue;
            }

            if (options[i].Length > 0)
            {
                hasNextUnnamed = true;
            }
            else if (hasNextUnnamed)
            {
                options[i] = Options.Names.Empty;
            }
        }

        return string.Join("\x20", options.Where(static o => !string.IsNullOrEmpty(o))); // Unicode whitespace is a valid path.
    }
}
