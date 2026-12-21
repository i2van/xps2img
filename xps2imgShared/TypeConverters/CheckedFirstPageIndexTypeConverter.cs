using System;
using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;

using Xps2Img.Shared.CommandLine;

namespace Xps2Img.Shared.TypeConverters
{
    public partial class CheckedFirstPageIndexTypeConverter : CheckedNullableIntTypeConverter
    {
        [GeneratedRegex(Options.ValidationExpressions.Regexps.FirstPageIndex)]
        private static partial Regex FirstPageIndexRegex();

        public CheckedFirstPageIndexTypeConverter()
            : base(Options.ValidationExpressions.FirstPageIndex)
        {
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            Validate(value);

            var strVal = value as string;

            if (!string.IsNullOrEmpty(strVal))
            {
                var match = FirstPageIndexRegex().Match(strVal);
                if (match.Success)
                {
                    var first = int.Parse(match.Groups["first"].Value, CultureInfo.InvariantCulture);

                    var hasSecond = int.TryParse(match.Groups["second"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var second);

                    var result = Math.Abs(second - first) + Convert.ToInt32(hasSecond);

                    Validate(result.ToString(CultureInfo.InvariantCulture));

                    return result;
                }
            }

            return base.ConvertFrom(context, culture, value);
        }
    }
}
