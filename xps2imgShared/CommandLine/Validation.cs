using System;

using CommandLine.Validation;

namespace Xps2Img.Shared.CommandLine
{
    public static class Validation
    {
        public static void ValidateProperty(object propertyValue, object validatorExpression, Func<string, bool> predicate = null)
        {
            if (string.IsNullOrEmpty(propertyValue as string))
            {
                return;
            }

            try
            {
                var validator = Parser.Parse(validatorExpression);
                validator.Validate(propertyValue.ToString(), predicate);
            }
            catch (ValidationException ex)
            {
                var message = ex.Message.ToCharArray();
                message[0] = char.ToUpper(message[0]);
                throw new ValidationException(new string(message));
            }
        }

        public static bool IsAutoValue(string value) =>
            Resources.Strings.Auto.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
