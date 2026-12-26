using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Xps2ImgLib;

internal static class ImageScaler
{
    extension(BitmapSource bitmapSource)
    {
        public BitmapSource ScaleDown(int width, int height, double dpi)
        {
            var scaledBitmap = new TransformedBitmap(bitmapSource, new ScaleTransform((double)width / bitmapSource.PixelWidth, (double)height / bitmapSource.PixelHeight));

            // Scaled bitmap has DPI of the source, is scaled on every access and can't be locked for cropping.
            var bitmap = new WriteableBitmap(width, height, dpi, dpi, bitmapSource.Format, null);

            bitmap.Lock();

            try
            {
                var rect = new Int32Rect(0, 0, width, height);

                scaledBitmap.CopyPixels(rect, bitmap.BackBuffer, checked(bitmap.BackBufferStride * height), bitmap.BackBufferStride);
                bitmap.AddDirtyRect(rect);
            }
            finally
            {
                bitmap.Unlock();
            }

            return bitmap;
        }
    }
}
