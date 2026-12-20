using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using PixelFormat = System.Windows.Media.PixelFormat;

namespace Xps2ImgLib
{
    public static class ImagePixelFormatConverter
    {
        private static readonly Dictionary<ImagePixelFormat, PixelFormat> ImagePixelFormats = new Dictionary<ImagePixelFormat, PixelFormat>
        {
            [ImagePixelFormat.Bgr565]   = PixelFormats.Bgr565,
            [ImagePixelFormat.Bgr555]   = PixelFormats.Bgr555,
            [ImagePixelFormat.Palette8] = PixelFormats.Indexed8,
            [ImagePixelFormat.Palette4] = PixelFormats.Indexed4,
            [ImagePixelFormat.Palette2] = PixelFormats.Indexed2,
            [ImagePixelFormat.Palette1] = PixelFormats.Indexed1,
            [ImagePixelFormat.Gray32]   = PixelFormats.Gray32Float,
            [ImagePixelFormat.Gray16]   = PixelFormats.Gray16,
            [ImagePixelFormat.Gray8]    = PixelFormats.Gray8,
            [ImagePixelFormat.Gray4]    = PixelFormats.Gray4,
            [ImagePixelFormat.Gray2]    = PixelFormats.Gray2
        };

        private static readonly Dictionary<ImagePixelFormat, int> PaletteSizes = new Dictionary<ImagePixelFormat, int>
        {
            [ImagePixelFormat.Palette8] = 256,
            [ImagePixelFormat.Palette4] = 16,
            [ImagePixelFormat.Palette2] = 4,
            [ImagePixelFormat.Palette1] = 2
        };

        public static BitmapSource Convert(this BitmapSource bitmapSource, ImagePixelFormat imagePixelFormat)
        {
            if (imagePixelFormat == ImagePixelFormat.Auto)
            {
                return bitmapSource;
            }

            var formatConvertedBitmap = new FormatConvertedBitmap();

            formatConvertedBitmap.BeginInit();

            formatConvertedBitmap.Source = bitmapSource;
            formatConvertedBitmap.DestinationFormat = GetPixelFormat();

            if (TryGetPaletteSize(out var paletteSize))
            {
                formatConvertedBitmap.DestinationPalette = new BitmapPalette(bitmapSource, paletteSize);
            }

            formatConvertedBitmap.EndInit();

            return formatConvertedBitmap;

            PixelFormat GetPixelFormat() =>
                ImagePixelFormats.TryGetValue(imagePixelFormat, out var pixelFormat)
                    ? pixelFormat
                    : throw new ArgumentOutOfRangeException(nameof(imagePixelFormat), imagePixelFormat, $"Unexpected: Unknown {nameof(ImagePixelFormat)}");

            bool TryGetPaletteSize(out int size) =>
                PaletteSizes.TryGetValue(imagePixelFormat, out size);
        }
    }
}
