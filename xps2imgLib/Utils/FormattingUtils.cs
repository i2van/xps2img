using System;

namespace Xps2ImgLib.Utils;

public static class FormattingUtils
{
    extension(int position)
    {
        public string GetNumberFormat(double count, bool padZeros) =>
            string.Format(padZeros ? "{{{0}:D{1}}}" : "{{{0},{1}}}", position, (int)(Math.Log10(count) + 1));
    }

    extension(double count)
    {
        private string GetNumberFormat() =>
            GetNumberFormat(0, count, true);
    }

    extension(int count)
    {
        internal string GetNumberFormat() =>
            GetNumberFormat((double)count);
    }
}
