using System.Collections.Generic;

using Xps2Img.Shared.CommandLine;
using Xps2ImgUI.Settings;

namespace Xps2ImgUI.Utils.UI
{
    public static partial class HelpUtils
    {
        private const string HelpUrl = "https://github.com/i2van/xps2img#";
        private const string ReleasesUrl = "https://github.com/i2van/xps2img/releases";

        private const string HelpTopicContents      = "readme";

        public const string HelpTopicPreferences    = "preferences";
        public const string HelpTopicOptions        = "command-line-options";

        private const string HelpTopicXpsFile       = "xps-document";
        private const string HelpTopicPageNumbers   = "pages";

        private static readonly Dictionary<string, string> CategoryToTopicMap = new Dictionary<string, string>
        {
            // Options.
            [Options.Categories.Parameters]         = HelpTopicXpsFile,
            [Options.Categories.Options]            = HelpTopicPageNumbers,

            // Preferences.
            [Preferences.Categories.Interface]      = "interface",
            [Preferences.Categories.Confirmations]  = "confirmations",
            [Preferences.Categories.Conversion]     = "conversion",
            [Preferences.Categories.Updates]        = "updates"
        };

        private static readonly Dictionary<string, string> PropertyToTopicMap = new Dictionary<string, string>
        { 
            // Options.
            [Options.Properties.SrcFile]                = HelpTopicXpsFile, 
            [Options.Properties.OutDir]                 = "output-folder",
            [Options.Properties.Profile]                = "profile",
            [Options.Properties.PostAction]             = "after-conversion",
            [Options.Properties.Pages]                  = HelpTopicPageNumbers,
            [Options.Properties.FileType]               = "image-type",
            [Options.Properties.JpegQuality]            = "jpeg-quality",
            [Options.Properties.TiffCompression]        = "tiff-compression",
            [Options.Properties.PreferDpiOverSize]      = "image-dpi-instead-of-size",
            [Options.Properties.RequiredSize]           = "image-size",
            [Options.Properties.Dpi]                    = "image-dpi",
            [Options.Properties.PageCrop]               = "crop-white-margins",
            [Options.Properties.PageCropThreshold]      = "crop-white-threshold",
            [Options.Properties.PageCropMargin]         = "cropped-margins",
            [Options.Properties.ImagePixelFormat]       = "image-pixel-format",
            [Options.Properties.UseFileNameAsImageName] = "image-prefix-includes-document-name",
            [Options.Properties.ImageName]              = "image-prefix",
            [Options.Properties.FirstPageIndex]         = "first-page-index",
            [Options.Properties.PrelimsPrefix]          = "preliminaries-prefix",
            [Options.Properties.ProcessorsNumber]       = "processors",
            [Options.Properties.ProcessPriority]        = "processors-priority",
            [Options.Properties.CpuAffinity]            = "processors-affinity",
            [Options.Properties.IgnoreExisting]         = "ignore-existing-images",
            [Options.Properties.IgnoreErrors]           = "ignore-conversion-errors",

            // Preferences.
            [Preferences.Properties.AutoCompleteFilenames]        = "auto-complete-filenames",
            [Preferences.Properties.AutoSaveSettings]             = "auto-save-parameters-and-options",
            [Preferences.Properties.ClassicLook]                  = "classic-look",
            [Preferences.Properties.FlashWhenCompleted]           = "flash-when-completed",
            [Preferences.Properties.ShowElapsedTimeAndStatistics] = "show-elapsed-time-and-statistics",
            [Preferences.Properties.ConfirmOnAfterConversion]     = "confirm-after-conversion",
            [Preferences.Properties.ConfirmOnDelete]              = "confirm-delete",
            [Preferences.Properties.ConfirmOnExit]                = "confirm-exit",
            [Preferences.Properties.ConfirmOnStop]                = "confirm-stop-conversion",
            [Preferences.Properties.AlwaysResume]                 = "always-resume",
            [Preferences.Properties.SuggestResume]                = "suggest-resume",
            // GitHub suffixes the duplicate heading anchor (the CLI option comes first).
            [Preferences.Properties.ShortenExtension]             = "shorten-image-extension-1",
            [Preferences.Properties.CheckForUpdates]              = "check-for-updates",
            [Preferences.Properties.UseFullExePath]               = "use-full-executable-path-at-command-line"
        };
    }
}
