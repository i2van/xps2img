namespace Xps2Img.Shared.CommandLine
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public partial class Options
    {
        // ReSharper disable once MemberCanBePrivate.Global
        public static class ShortOptions
        {
            public const char FirstPageIndex    = 'a';
            public const char Batch             = 'b';
            public const char ProcessPriority   = 'c';
            public const char Dpi               = 'd';
            public const char Test              = 'e';
            public const char FileType          = 'f';
            public const char IgnoreErrors      = 'g';
            // Help: 'h'
            public const char ImageName         = 'i';
            public const char Profile           = 'j';
            public const char IgnoreExisting    = 'k';
            public const char PageCropThreshold = 'l';
            public const char PageCropMargin    = 'm';
            public const char ShortenExtension  = 'n';
            public const char PageCrop          = 'o';
            public const char Pages             = 'p';
            public const char JpegQuality       = 'q';
            public const char RequiredSize      = 'r';
            public const char SilentMode        = 's';
            public const char TiffCompression   = 't';
            // Free: 'u'
            public const char ImagePixelFormat  = 'v';
            public const char PostAction        = 'w';
            public const char PrelimsPrefix     = 'x';
            public const char CpuAffinity       = 'y';
            // Free: 'z'
        }
    }
}
