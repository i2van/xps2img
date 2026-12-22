using System;

namespace Xps2ImgLib;

internal static partial class ImageProcessor
{
    public readonly record struct Parameters<T>(IntPtr Data, uint Stride, int Width, int Height, T Parameter);

    private static class Parameters
    {
        public static Parameters<T> Create<T>(IntPtr data, uint stride, int width, int height, T param)
        {
            return new Parameters<T>(data, stride, width, height, param);
        }
    }
}
