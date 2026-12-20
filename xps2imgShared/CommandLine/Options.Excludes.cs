using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace Xps2Img.Shared.CommandLine
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public partial class Options
    {
        // ReSharper disable once InconsistentNaming
        private static readonly string[] ExcludedUIOptions = { Names.Processors, Names.Batch };
        public  static readonly string[] ExcludedOnLaunch  = ExcludedUIOptions.Concat(new[] { ShortOptions.Pages.ToString(CultureInfo.InvariantCulture) }).ToArray();

        public static readonly string[] ExcludeOnResumeCheck =
        {
            Properties.Profile,
            Properties.ProcessorsNumber,
            Properties.ProcessPriority,
            Properties.PostAction,
            Properties.IgnoreExisting,
            Properties.IgnoreErrors
        };

        private string ExcludePreferDpiOverSize =>
            (PreferDpiOverSize ? ShortOptions.RequiredSize : ShortOptions.Dpi).ToString();

        [Browsable(false)]
        public string[] ExcludedOnSave =>
            new [] { Names.Internal, Names.Batch }.Concat(new[] { ExcludePreferDpiOverSize }).ToArray();

        [Browsable(false)]
        public string[] ExcludedOnView =>
            ExcludedOnSave.Concat(ExcludedUIOptions).ToArray();
    }
}
