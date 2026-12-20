using Xps2Img.Shared.CommandLine;

namespace Xps2Img.Shared.TypeEditors.Dialogs
{
    public class JpegQualityEditor : IntEditor
    {
        protected override int DefaultValue =>
            Options.Defaults.JpegQualityValue;

        protected override int MinValue =>
            Options.ValidationExpressions.MinJpegQualityValue;

        protected override int MaxValue =>
            Options.ValidationExpressions.MaxJpegQualityValue;

        protected override int TrackBarTickFrequency => 5;
        protected override int TrackBarLargeChange => 5;

        protected override int[] Values =>
            Options.Defaults.JpegQualityValues;
    }
}
