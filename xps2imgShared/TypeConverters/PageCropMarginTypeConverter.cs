using System.Text.RegularExpressions;

namespace Xps2Img.Shared.TypeConverters
{
    public partial class PageCropMarginTypeConverter : SizeTypeConverter
    {
        public const string ValidationRegex = @"(?:^\s*(?<width>0+|[1-9]\d{0,7})\s*[\s+x;]?\s*$)|(?:^\s*[\s+x;]\s*(?<height>0+|[1-9]\d{0,7})\s*$)|(?:^\s*(?<width>0+|[1-9]\d{0,7})\s*[\s+x;]?\s*(?<height>0+|[1-9]\d{0,7})\s*$)";

        [GeneratedRegex(ValidationRegex)]
        private static partial Regex Filter();

        public PageCropMarginTypeConverter() : base(Filter(), Supports.Both | Supports.Zero)
        {
        }
    }
}
