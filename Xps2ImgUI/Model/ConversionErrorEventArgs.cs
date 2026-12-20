using System;
using System.Globalization;

namespace Xps2ImgUI.Model
{
    public class ConversionErrorEventArgs: EventArgs
    {
        public string Message { get; }
        public int? Page { get; }

        public ConversionErrorEventArgs(string message, string pageText = null)
        {
            Message = message;

            if (!string.IsNullOrEmpty(pageText) && int.TryParse(pageText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page) && page > 0)
            {
                Page = page;
            }
        }
    }
}
