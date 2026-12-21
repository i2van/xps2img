using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

using CommandLine.Interfaces;

namespace CommandLine.Validation.Validators
{
    public partial class IntValidator : ValidatorBase
    {
        [GeneratedRegex(@"^\s*(?<lowerBound>0*[1-9]\d{1,7})\s*-\s*(?<upperBound>0*[1-9]\d{1,7})\s*$")]
        private static partial Regex Filter();
        private static readonly CultureInfo CultureInfo = CultureInfo.InvariantCulture;

        public static IValidator Create(object validation)
        {
            if (!(validation is string val))
            {
                return null;
            }

            var match = Filter().Match(val);
            return match.Success ?
                     new IntValidator(match.Groups["lowerBound"].Value, match.Groups["upperBound"].Value) :
                     null;
        }

        private readonly int _lowerBound;
        private readonly int _upperBound;

        private IntValidator(string lowerBound, string upperBound)
        {
            _lowerBound = ParseInt(lowerBound);
            _upperBound = ParseInt(upperBound);

            Debug.Assert(_lowerBound <= _upperBound);

            int ParseInt(string str) => int.Parse(str, CultureInfo);
        }

        protected override bool IsValid(string value) =>
            int.TryParse(value, NumberStyles.Integer, CultureInfo, out var val) &&
            _lowerBound <= val && val <= _upperBound;

        protected override string Message =>
            string.Format(Resources.Strings.Validation_IntValidator, _lowerBound, _upperBound);
    }
}