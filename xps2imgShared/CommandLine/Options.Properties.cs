namespace Xps2Img.Shared.CommandLine
{
    public partial class Options
    {
        public static class Properties
        {
            public const string SrcFile                = nameof(Options.SrcFile);
            public const string OutDir                 = nameof(Options.OutDir);
            public const string Profile                = nameof(Options.Profile);
            public const string PostAction             = nameof(Options.PostAction);
            public const string Pages                  = nameof(Options.Pages);
            public const string FileType               = nameof(Options.FileType);
            public const string JpegQuality            = nameof(Options.JpegQuality);
            public const string TiffCompression        = nameof(Options.TiffCompression);
            public const string PreferDpiOverSize      = nameof(Options.PreferDpiOverSize);
            public const string RequiredSize           = nameof(Options.RequiredSize);
            public const string Dpi                    = nameof(Options.Dpi);
            public const string PageCrop               = nameof(Options.PageCrop);
            public const string PageCropThreshold      = nameof(Options.PageCropThreshold);
            public const string PageCropMargin         = nameof(Options.PageCropMargin);
            public const string ImagePixelFormat       = nameof(Options.ImagePixelFormat);
            public const string UseFileNameAsImageName = nameof(Options.UseFileNameAsImageName);
            public const string ImageName              = nameof(Options.ImageName);
            public const string FirstPageIndex         = nameof(Options.FirstPageIndex);
            public const string PrelimsPrefix          = nameof(Options.PrelimsPrefix);
            public const string ProcessorsNumber       = nameof(Options.ProcessorsNumber);
            public const string ProcessPriority        = nameof(Options.ProcessPriority);
            public const string CpuAffinity            = nameof(Options.CpuAffinity);
            public const string IgnoreExisting         = nameof(Options.IgnoreExisting);
            public const string IgnoreErrors           = nameof(Options.IgnoreErrors);
            public const string Test                   = nameof(Options.Test);
        }
    }
}
