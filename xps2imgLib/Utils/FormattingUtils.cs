using System;

namespace Xps2ImgLib.Utils
{
    public static class FormattingUtils
    {
        public static string GetNumberFormat(this int position, double count, bool padZeros) =>
            string.Format(padZeros ? "{{{0}:D{1}}}" : "{{{0},{1}}}", position, (int)(Math.Log10(count) + 1));

        public static string GetNumberFormat(this double count) =>
            GetNumberFormat(0, count, true);

        public static string GetNumberFormat(this int count) =>
            GetNumberFormat((double)count);
    }
}
