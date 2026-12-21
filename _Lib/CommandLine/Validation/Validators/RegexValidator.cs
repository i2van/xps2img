using System;
using System.Text.RegularExpressions;

using CommandLine.Interfaces;

namespace CommandLine.Validation.Validators
{
    public partial class RegexValidator : ValidatorBase
    {
        [GeneratedRegex(@"^/(?<regex>[\s\S]+?)/(?<options>[ims]*)$")]
        private static partial Regex Filter();

        private readonly Regex _validator;

        public static IValidator Create(object validation)
        {
            try
            {
                return new RegexValidator(validation as string);
            }
            catch
            {
                return null;
            }
        }

        public RegexValidator(string validation)
        {
            if (validation == null)
            {
                throw new ArgumentNullException(nameof(validation));
            }

            var match = Filter().Match(validation);
            if (!match.Success)
            {
                throw new ArgumentException("Invalid validation string");
            }

            _validator = CreateRegexp(match.Groups["regex"].Value, match.Groups["options"].Value);
        }

        public RegexValidator(string regexp, string options = null) =>
            _validator = CreateRegexp(regexp, options);

        private static Regex CreateRegexp(string regexp, string options)
        {
            var regexOptions = RegexOptions.None;
            foreach (var option in (options ?? string.Empty).ToCharArray())
            {
                // ReSharper disable once SwitchStatementMissingSomeCases
                switch (option)
                {
                    case 'i': regexOptions |= RegexOptions.IgnoreCase; break;
                    case 'm': regexOptions |= RegexOptions.Multiline;  break;
                    case 's': regexOptions |= RegexOptions.Singleline; break;
                }
            }

            return new Regex(regexp, regexOptions);
        }

        protected override bool IsValid(string value) =>
            _validator.IsMatch(value);

        protected override string Message =>
            Resources.Strings.Validation_RegexValidator;
    }
}