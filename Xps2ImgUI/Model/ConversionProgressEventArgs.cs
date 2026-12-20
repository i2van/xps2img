using System;

namespace Xps2ImgUI.Model
{
    public class ConversionProgressEventArgs: EventArgs
    {
        public double Percent { get; }
        public int Page { get; }
        public string Pages { get; }
        public string File { get; }

        public ConversionProgressEventArgs(double percent, int page, string pages, string file)
        {
            Percent = percent;
            Page = page;
            Pages = pages;
            File = file;
        }
    }
}
