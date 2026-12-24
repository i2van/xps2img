using System;
using System.Globalization;

namespace Xps2ImgUI.Model;

internal sealed class ConversionErrorEventArgs: EventArgs
{
    public string Message { get; }
    public string? Details { get; }
    public int? Page { get; }

    public ConversionErrorEventArgs(string message, string? details = null, string? pageText = null)
    {
        Message = message;
        Details = details;

        if (!string.IsNullOrWhiteSpace(pageText) && int.TryParse(pageText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page) && page > 0)
        {
            Page = page;
        }
    }
}
