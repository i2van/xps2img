using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Design;

using CommandLine;
using CommandLine.Utils;

using Xps2Img.Shared.Attributes.UI;
using Xps2Img.Shared.CommandLine.Validators;
using Xps2Img.Shared.Enums;
using Xps2Img.Shared.TypeConverters;
using Xps2Img.Shared.TypeEditors;
using Xps2Img.Shared.TypeEditors.Dialogs;

using Xps2ImgLib;

using UIOption = Xps2Img.Shared.Attributes.Options.OptionAttribute;
using UIUnnamedOption = Xps2Img.Shared.Attributes.Options.UnnamedOptionAttribute;

// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace Xps2Img.Shared.CommandLine
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public partial class Options
    {
        // ReSharper disable once MemberCanBeProtected.Global
        public Options() =>
            ReflectionUtils.SetDefaultValues(this);

        private const string DescriptionKeyPostfix = "Cmd";

        [Category(Categories.Parameters)]
        [UnnamedOption(ConverterType = typeof(FilePathTypeConverter), ValidationExpression = typeof(FilePathValidator), DescriptionKey = Properties.SrcFile + DescriptionKeyPostfix)]
        [UIUnnamedOption]
        [Editor(typeof(SelectXpsFileEditor), typeof(UITypeEditor))]
        [DefaultValue(null)]
        [TypeConverter(typeof(FilePathTypeConverter))]
        public string SrcFile { get; set; }

        [Category(Categories.Parameters)]
        [UnnamedOption(false, ConverterType = typeof(FolderPathTypeConverter), ValidationExpression = typeof(FolderPathValidator), DescriptionKey = Properties.OutDir + DescriptionKeyPostfix)]
        [UIUnnamedOption(false)]
        [Editor(typeof(SelectXpsFolderEditor), typeof(UITypeEditor))]
        [DefaultValue(null)]
        [TypeConverter(typeof(FolderPathTypeConverter))]
        public string OutDir { get; set; }

        [Category(Categories.Parameters)]
        [Option(ShortOptions.Profile, DefaultValue = Defaults.Profile, DescriptionKey = Properties.Profile + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.Profile)]
        [TypeConverter(typeof(OptionsEnumConverter<Profile>))]
        [DefaultValue(Profile.Quality)]
        public Profile Profile { get; set; }

        [Category(Categories.Parameters)]
        [Option(ShortOptions.PostAction, ConverterType = typeof(PostActionTypeConverter), DescriptionKey = Properties.PostAction + DescriptionKeyPostfix)]
        [TypeConverter(typeof(PostActionTypeConverter))]
        [DefaultValue(PostAction.DoNothing)]
        public PostAction PostAction { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.Pages, ConverterType = typeof(PagesTypeConverter), ValidationExpression = typeof(PagesValidator), DescriptionKey = Properties.Pages + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.Pages)]
        [DefaultValue(null)]
        [Editor(typeof(OrdinalEditor), typeof(UITypeEditor))]
        [TypeConverter(typeof(PagesTypeConverter))]
        public List<Interval> Pages { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.FileType, DefaultValue = Defaults.FileType, DescriptionKey = Properties.FileType + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.FileType)]
        [DefaultValue(ImageType.Png)]
        [TypeConverter(typeof(OptionsEnumConverter<ImageType>))]
        public ImageType FileType { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.JpegQuality, DefaultValue = Defaults.JpegQuality, ValidationExpression = ValidationExpressions.JpegQuality, DescriptionKey = Properties.JpegQuality + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.JpegQuality)]
        [DefaultValue(Defaults.JpegQualityValue)]
        [DynamicPropertyFilter(Properties.FileType, ImageType.Jpeg)]
        [TypeConverter(typeof(JpegNullableIntTypeConverter))]
        [Editor(typeof(JpegQualityEditor), typeof(UITypeEditor))]
        public int? JpegQuality { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.TiffCompression, DefaultValue = Defaults.TiffCompression, ConverterType = typeof(TiffCompressOptionEnumConverter), DescriptionKey = Properties.TiffCompression + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.TiffCompression)]
        [DefaultValue(TiffCompressOption.Zip)]
        [DynamicPropertyFilter(Properties.FileType, ImageType.Tiff)]
        [TypeConverter(typeof(TiffCompressOptionEnumConverter))]
        public TiffCompressOption TiffCompression { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptionType.None1, ArgumentExpectancy.No, Flags = OptionFlags.Internal)]
        [DefaultValue(true)]
        [TypeConverter(typeof(YesNoConverter))]
        [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
        public bool PreferDpiOverSize { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.RequiredSize, ConverterType = typeof (CheckedRequiredSizeTypeConverter), ValidationExpression = ValidationExpressions.RequiredSize, DescriptionKey = Properties.RequiredSize + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.RequiredSize)]
        [DefaultValue(null)]
        [DynamicPropertyFilter(Properties.PreferDpiOverSize, false)]
        [TypeConverter(typeof (CheckedRequiredSizeTypeConverter))]
        public Size? RequiredSize { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.Dpi, DefaultValue = Defaults.Dpi, ValidationExpression = ValidationExpressions.Dpi, DescriptionKey = Properties.Dpi + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.Dpi)]
        [DefaultValue(Defaults.DpiValue)]
        [DynamicPropertyFilter(Properties.PreferDpiOverSize, true)]
        [TypeConverter(typeof(CheckedDpiTypeConverter))]
        [Editor(typeof(DpiEditor), typeof(UITypeEditor))]
        public int? Dpi { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.PageCrop, DefaultValue = Defaults.PageCrop, DescriptionKey = Properties.PageCrop + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.PageCrop)]
        [TypeConverter(typeof(OptionsEnumConverter<PageCrop>))]
        [DefaultValue(PageCrop.None)]
        public PageCrop PageCrop { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.PageCropThreshold, DefaultValue = Defaults.PageCropThreshold, DescriptionKey = Properties.PageCropThreshold + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.PageCropThreshold)]
        [DynamicPropertyFilter(Properties.PageCrop, PageCrop.Crop)]
        [TypeConverter(typeof(OptionsEnumConverter<PageCropThreshold>))]
        [DefaultValue(PageCropThreshold.Normal)]
        public PageCropThreshold PageCropThreshold { get; set; }
        
        [Category(Categories.Options)]
        [Option(ShortOptions.PageCropMargin, ConverterType = typeof(CheckedPageCropMarginTypeConverter), ValidationExpression = ValidationExpressions.PageCropMargin, DescriptionKey = Properties.PageCropMargin + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.PageCropMargin)]
        [DynamicPropertyFilter(Properties.PageCrop, PageCrop.Crop)]
        [DynamicPropertyFilter(Properties.PageCrop, PageCrop.Fit)]
        [TypeConverter(typeof(CheckedPageCropMarginTypeConverter))]
        [DefaultValue(Defaults.PageCropMargin)]
        public Size? PageCropMargin { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.ImagePixelFormat, DefaultValue = Defaults.ImagePixelFormat, DescriptionKey = Properties.ImagePixelFormat + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.ImagePixelFormat)]
        [TypeConverter(typeof(OptionsEnumConverter<ImagePixelFormat>))]
        [DefaultValue(ImagePixelFormat.Auto)]
        public ImagePixelFormat ImagePixelFormat { get; set; }

        // ReSharper disable UnusedMember.Global

        [Category(Categories.Options)]
        [DefaultValue(false)]
        [TypeConverter(typeof(YesNoConverter))]
        [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
        public bool UseFileNameAsImageName
        {
            get => ImageName == Names.Empty;
            set => ImageName = value ? Names.Empty : Defaults.ImageName;
        }

        // ReSharper restore UnusedMember.Global

        [Category(Categories.Options)]
        [Option(ShortOptions.ImageName, ValidationExpression = ValidationExpressions.ImageName, DescriptionKey = Properties.ImageName + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.ImageName, AlwaysFormat = true)]
        [DefaultValue(Defaults.ImageName)]
        [DynamicPropertyFilter(Properties.UseFileNameAsImageName, false)]
        [TypeConverter(typeof(CheckedImageNameTypeConverter))]
        public string ImageName { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.FirstPageIndex, DefaultValue = Defaults.FirstPageIndex, ValidationExpression = ValidationExpressions.FirstPageIndex, Flags = OptionFlags.NoDefaultValueDescription, DescriptionKey = Properties.FirstPageIndex + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.FirstPageIndex)]
        [DefaultValue(Defaults.FirstPageIndexValue)]
        [TypeConverter(typeof(CheckedFirstPageIndexTypeConverter))]
        public int? FirstPageIndex { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.PrelimsPrefix, DefaultValue = Defaults.PrelimsPrefix, ValidationExpression = ValidationExpressions.PrelimsPrefix, DescriptionKey = Properties.PrelimsPrefix + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.PrelimsPrefix)]
        [DefaultValue(Defaults.PrelimsPrefix)]
        [TypeConverter(typeof(CheckedPrelimsPrefixTypeConverter))]
        public string PrelimsPrefix { get; set; }

        [Option(ShortOptions.ShortenExtension, ArgumentExpectancy.No)]
        [Browsable(false)]
        [UIOption(ShortOptions.ShortenExtension)]
        [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
        public bool ShortenExtension { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptionType.None2, ConverterType = typeof(ProcessorsNumberTypeConverter), Flags = OptionFlags.Internal)]
        [UIOption(Names.Processors)]
        [TypeConverter(typeof(ProcessorsNumberTypeConverter))]
        [DefaultValue(Defaults.Processors)]
        public int ProcessorsNumber { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.ProcessPriority, DefaultValue = Defaults.ProcessPriority, ConverterType = typeof(ProcessPriorityClassTypeConverter), Flags = OptionFlags.NoDefaultValueDescription, DescriptionKey = Properties.ProcessPriority + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.ProcessPriority)]
        [TypeConverter(typeof(ProcessPriorityClassTypeConverter))]
        [DefaultValue(ProcessPriorityClassTypeConverter.Auto)]
        public ProcessPriorityClass ProcessPriority { get; set; }

        private bool _batch;

        // ReSharper disable UnusedMember.Global

        [Browsable(false)]
        [Option(ShortOptions.Batch, ArgumentExpectancy.No, Flags = OptionFlags.Internal)]
        [UIOption(Names.Batch)]
        [DefaultValue(false)]
        public bool Batch
        {
            get => _batch;

            set
            {
                _batch = value;
                if (_batch)
                {
                    PostAction = PostActionTypeConverter.ChooseAction(PostAction, PostAction.Exit);
                }
            }
        }

        // ReSharper restore UnusedMember.Global

        [Category(Categories.Options)]
        [Option(ShortOptions.CpuAffinity, ValidationExpression = typeof(CpuAffinityValidator), DescriptionKey = Properties.CpuAffinity + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.CpuAffinity)]
        [DefaultValue(null)]
        [Editor(typeof(CpuAffinityEditor), typeof(UITypeEditor))]
        [TypeConverter(typeof(CpuAffinityTypeConverter))]
        public IntPtr? CpuAffinity { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.IgnoreExisting, ArgumentExpectancy.No, DescriptionKey = Properties.IgnoreExisting + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.IgnoreExisting)]
        [DefaultValue(false)]
        [TypeConverter(typeof(YesNoConverter))]
        [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
        public bool IgnoreExisting { get; set; }

        [Category(Categories.Options)]
        [Option(ShortOptions.IgnoreErrors, ArgumentExpectancy.No, DescriptionKey = Properties.IgnoreErrors + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.IgnoreErrors)]
        [DefaultValue(false)]
        [TypeConverter(typeof(YesNoConverter))]
        [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
        public bool IgnoreErrors { get; set; }

        [Option(ShortOptions.SilentMode, ArgumentExpectancy.No)]
        [Browsable(false)]
        [DefaultValue(false)]
        public virtual bool Silent { get; set; }

        // ReSharper disable once MemberCanBeProtected.Global
        [Category(Categories.Options)]
#if DEBUG
        [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
#else
        [Browsable(false)]
#endif
        [Option(ShortOptions.Test, ArgumentExpectancy.No, DescriptionKey = Properties.Test + DescriptionKeyPostfix)]
        [UIOption(ShortOptions.Test)]
        [DefaultValue(false)]
        [TypeConverter(typeof(YesNoConverter))]
        public virtual bool Test { get; set; }

        [Option(ShortOptionType.None4, ArgumentExpectancy.No)]
        [Browsable(false)]
        [DefaultValue(false)]
        public bool Clean { get; set; }
    }
}
