using System.Runtime.CompilerServices;
using System.Windows;

namespace Xps2ImgLib
{
    // ReSharper disable once IdentifierTypo
    public static unsafe class ImageMeasurer
    {
        public static Int32Rect GetCropRectangle(void* bitmap, int stride, int width, int height, int colorToSkipThreshold)
        {
            var left = width;
            var top = height;
            var right = 0;
            var bottom = 0;

            for (var row = 0; row < height; row++)
            {
                int column;

                var rowData = (uint*)((byte*)bitmap + row * stride);
                var data = rowData;

                for (column = 0; column < width && SkipColor(data++, colorToSkipThreshold); column++)
                {
                }

                if (column < left)
                {
                    left = column;
                    if (row < top)
                    {
                        top = row;
                    }
                }

                data = rowData + width - 1;

                var prevColumn = column;
                for (; column < width && SkipColor(data--, colorToSkipThreshold); column++)
                {
                }

                if (column >= width)
                {
                    continue;
                }

                column = width - column + prevColumn;
                if (column > right)
                {
                    right = column;
                }

                if (row > bottom)
                {
                    bottom = row;
                }
            }

            if (left >= width)
            {
                left = 0;
            }

            if (top >= height)
            {
                top = 0;
            }

            return new Int32Rect(left, top, right - left, bottom - top);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool SkipColor(uint* data, int colorToSkipThreshold)
        {
            if (colorToSkipThreshold == 0)
            {
                return ~*data << 8 == 0;
            }

            var rgb = ~*data;
            var rgbPtr = (byte*)&rgb;

            var r = *(rgbPtr + 2);
            var g = *(rgbPtr + 1);
            var b = *rgbPtr;

            return 299*r + 587*g + 114*b < colorToSkipThreshold;
        }
    }
}