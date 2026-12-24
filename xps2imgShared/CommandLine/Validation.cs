using System;
using System.Globalization;

using CommandLine.Validation;

using Xps2Img.Shared.Localization.TypeConverters;

namespace Xps2Img.Shared.CommandLine;

internal static class Validation
{
    public static void ValidateProperty(object? propertyValue, object validatorExpression, Func<string, bool>? predicate = null)
    {
        if (propertyValue is not string { Length: > 0 } value)
        {
            return;
        }

        try
        {
            var validator = Parser.Parse(validatorExpression)!;
            validator.Validate(value, predicate);
        }
        catch (ValidationException ex)
        {
            var message = ex.Message.ToCharArray();
            message[0] = char.ToUpper(message[0]);
            throw new ValidationException(new string(message));
        }
    }

    // Command line values are never localized, they are converted using invariant culture.
    public static string GetAutoValue(CultureInfo? culture) =>
        LocalizableEnumConverter.IsInvariant(culture) ? Options.ValidationExpressions.AutoValue : Resources.Strings.Auto;

    public static bool IsAutoValue(string? value, CultureInfo? culture) =>
        GetAutoValue(culture).Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase);
}
