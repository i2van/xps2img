using System;
using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media.Imaging;

using Size = System.Drawing.Size;

namespace Xps2ImgLib;

internal static class ImageWriter
{
    private static BitmapEncoder CreateEncoder(ImageType imageType, ImageOptions? imageOptions)
    {
        imageOptions = imageOptions ?? ImageOptions.Default;

        return imageType switch
        {
            ImageType.Png  => new PngBitmapEncoder(),
            ImageType.Jpeg => new JpegBitmapEncoder { QualityLevel = imageOptions.JpegQualityLevel },
            ImageType.Tiff => new TiffBitmapEncoder { Compression = (System.Windows.Media.Imaging.TiffCompressOption) imageOptions.TiffCompression },
            ImageType.Bmp  => new BmpBitmapEncoder(),
            ImageType.Gif  => new GifBitmapEncoder(),
            _ => throw new InvalidOperationException(string.Format(Resources.Strings.UnexpectedValueFormat, nameof(ImageType), imageType))
        };
    }

    private static readonly ConcurrentDictionary<ImageType, string> ImageTypeExtensions = [];

    public static string GetImageExtension(ImageType imageType, bool shortenExtension)
    {
        var extension = ImageTypeExtensions.GetOrAdd(imageType, static type => CreateEncoder(type, new ImageOptions()).CodecInfo.FileExtensions.Split(',')[0]);

        return shortenExtension && extension.Length > 4
                ? extension.Remove(extension.Length - 2, 1)
                : extension;
    }

    public static void Write(string fileName, IPageRenderer pageRenderer)
    {
        var parameters = pageRenderer.Parameters;

        var imageType = parameters.ImageType;

        var fullFileName = fileName + GetImageExtension(imageType, parameters.ShortenExtension);

        pageRenderer.FireOnProgress(fullFileName);

        if (parameters.IgnoreExisting && File.Exists(fullFileName))
        {
            return;
        }

        pageRenderer.ThrowIfCancelled();

        var bitmapSource = Crop(pageRenderer);

        pageRenderer.ThrowIfCancelled();

        bitmapSource = bitmapSource.Convert(parameters.ImagePixelFormat);

        pageRenderer.ThrowIfCancelled();

        if (parameters.Test)
        {
            return;
        }

        var bitmapEncoder = CreateEncoder(imageType, parameters.ImageOptions);
        bitmapEncoder.Frames.Add(BitmapFrame.Create(bitmapSource));

        pageRenderer.ThrowIfCancelled();

        Save(bitmapEncoder, fullFileName);
    }

    private const string TempExtension = ".xps2img.tmp";

    // Deletes files left by the terminated processes for all the image types.
    public static void DeleteTempFiles(string folder)
    {
        foreach (var file in Directory.GetFiles(folder, "*" + TempExtension))
        {
            try
            {
                DeleteUnusedFile(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // File is in use.
            }
        }
    }

    // Unlike File.Delete, fails if file is being written by another process.
    private static void DeleteUnusedFile(string file)
    {
        var fileInfo = new FileInfo(file);

        if (fileInfo.IsReadOnly)
        {
            fileInfo.IsReadOnly = false;
        }

        // Target of the link would be deleted instead of the link.
        if (fileInfo.LinkTarget is not null)
        {
            File.Delete(file);
            return;
        }

        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None, 1, FileOptions.DeleteOnClose))
        {
        }
    }

    // Name is constant, so file left by the terminated process is replaced by the next conversion or is deleted by the clean.
    private static string GetTempFileName(string fullFileName)
    {
        const int maxNameLength = 255;

        var name = Path.GetFileName(fullFileName);

        // Page number is at the end of the name.
        return Path.Join(Path.GetDirectoryName(fullFileName), name[Math.Max(0, name.Length + TempExtension.Length - maxNameLength)..] + TempExtension);
    }

    // Image is either complete or is not changed, even if process is terminated.
    private static void Save(BitmapEncoder bitmapEncoder, string fullFileName)
    {
        if (File.Exists(fullFileName))
        {
            // Unlike the move, reports name of the image which can't be overwritten.
            using (new FileStream(fullFileName, FileMode.Open, FileAccess.Write, FileShare.None))
            {
            }
        }

        var tempFileName = GetTempFileName(fullFileName);

        // Is not overwritten, as it might be a link to another file.
        if (File.Exists(tempFileName))
        {
            DeleteUnusedFile(tempFileName);
        }

        // Is kept open while being moved, so another process converting to the same folder can't overwrite it.
        using var fileStream = new FileStream(tempFileName, FileMode.CreateNew, FileAccess.Write, FileShare.Delete);

        try
        {
            bitmapEncoder.Save(fileStream);
            fileStream.Flush(true);

            File.Move(tempFileName, fullFileName, true);
        }
        catch
        {
            DeleteTempFile();
            throw;
        }

        void DeleteTempFile()
        {
            try
            {
                File.Delete(tempFileName);
            }
            catch
            {
                // Original exception is more important.
            }
        }
    }

    private static BitmapSource Crop(IPageRenderer pageRenderer)
    {
        var parameters = pageRenderer.Parameters;

        var pageCrop = parameters.PageCrop;
        var pageCropMargin = parameters.PageCropMargin;
        var pageCropThreshold = (int)parameters.PageCropThreshold;
        
        if (pageCrop == PageCrop.None)
        {
            return pageRenderer.GetBitmap();
        }

        if (pageCrop == PageCrop.Crop)
        {
            var bitmapSource = pageRenderer.GetBitmap();

            pageRenderer.ThrowIfCancelled();

            return bitmapSource.Crop(pageCropThreshold, pageCropMargin.Width, pageCropMargin.Height);
        }

        if (pageCrop == PageCrop.Fit)
        {
            return CropToFit(pageRenderer);
        }

        throw new ArgumentOutOfRangeException(nameof(pageRenderer), pageCrop, string.Format(Resources.Strings.UnexpectedValueFormat, nameof(PageCrop), pageCrop));
    }

    private static BitmapSource CropToFit(IPageRenderer pageRenderer)
    {
        var parameters = pageRenderer.Parameters;

        var pageCropMargin = parameters.PageCropMargin;
        const int pageCropThreshold = 140000; // Gives best results with this algorithm so far.

        var fitWidth = (parameters.RequiredSize ?? new Size()).Height <= 0;

        var bitmapSource = pageRenderer.GetDefaultBitmap();

        pageRenderer.ThrowIfCancelled();

        var cropRect = bitmapSource.GetCropRectangle(pageCropThreshold);
        var desiredSize = pageRenderer.GetBitmapSize();

        try
        {
            pageRenderer.ThrowIfCancelled();

            var marginWidth  = pageCropMargin.Width  * 2 + 2;
            var marginHeight = pageCropMargin.Height * 2 + 2;

            var desiredSizeWidth  = desiredSize.Width;
            var desiredSizeHeight = desiredSize.Height;

            var xRatio = cropRect.Width  != 0 ? (desiredSizeWidth  > marginWidth  ? desiredSizeWidth  - marginWidth  : desiredSizeWidth)  / (double)cropRect.Width  : 1;
            var yRatio = cropRect.Height != 0 ? (desiredSizeHeight > marginHeight ? desiredSizeHeight - marginHeight : desiredSizeHeight) / (double)cropRect.Height : 1;

            var fitSize = fitWidth ? new Size((int)Math.Round(bitmapSource.Width  * xRatio), 0) : new Size(0, (int)Math.Round(bitmapSource.Height * yRatio));

            bitmapSource = pageRenderer.GetBitmap(fitSize);

            var fitCropRect = bitmapSource.GetCropRectangle(pageCropThreshold, pageCropMargin.Width, pageCropMargin.Height);

            if (fitWidth)
            {
                fitCropRect.Width  = desiredSizeWidth;
            }
            else
            {
                fitCropRect.Height = desiredSizeHeight;
            }

            pageRenderer.ThrowIfCancelled();

            return bitmapSource.Crop(fitCropRect);
        }
        catch (Exception ex)
        {
            if (ex is OverflowException || ex is OutOfMemoryException || ex is ArgumentException)
            {
                return pageRenderer.GetBitmap();
            }

            throw;
        }
    }
}
