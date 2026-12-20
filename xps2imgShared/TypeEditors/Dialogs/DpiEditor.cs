namespace Xps2Img.Shared.TypeEditors.Dialogs
{
    public class DpiEditor : IntEditor
    {
        protected override int DefaultValue =>
            Controls.Settings.Dpi.DefaultValue;

        protected override int MinValue =>
            Controls.Settings.Dpi.MinValue;

        protected override int MaxValue =>
            Controls.Settings.Dpi.MaxValue;

        protected override int TrackBarTickFrequency =>
            Controls.Settings.Dpi.TrackBarTickFrequency;

        protected override int TrackBarLargeChange =>
            Controls.Settings.Dpi.TrackBarLargeChange;

        protected override int[] Values =>
            Controls.Settings.Dpi.Values;
    }
}
