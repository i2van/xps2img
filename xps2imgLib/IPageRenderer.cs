using System.Drawing;
using System.Windows.Media.Imaging;

namespace Xps2ImgLib;

internal interface IPageRenderer
{
    Converter.Parameters Parameters { get; }

    BitmapSource GetBitmap(Size? requiredSize = null);
    BitmapSource GetDefaultBitmap();

    Size GetBitmapSize();

    void FireOnProgress(string fileName);

    void ThrowIfCancelled();
}
