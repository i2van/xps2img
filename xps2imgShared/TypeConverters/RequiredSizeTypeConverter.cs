using System.Text.RegularExpressions;

namespace Xps2Img.Shared.TypeConverters
{
    public partial class RequiredSizeTypeConverter : SizeTypeConverter
    {
        public const string ValidationRegex = @"(?:^\s*(?<width>[1-9]\d{1,7})\s*[\s+x;]?\s*$)|(?:^\s*[\s+x;]\s*(?<height>[1-9]\d{1,7})\s*$)";

        [GeneratedRegex(ValidationRegex)]
        private static partial Regex Filter();

        public RequiredSizeTypeConverter() : base(Filter())
        {
        }
    }
}
