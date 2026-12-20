using System;

namespace Xps2ImgLib
{
    [Serializable]
    public class ConversionFailedException : ConversionException
    {
        public int Page { get; private set; }

        public ConversionFailedException()
        {
        }

        public ConversionFailedException(string message) :
            base(message)
        {
        }

        public ConversionFailedException(string message, Exception innerException) :
            base(message, innerException)
        {
        }

        public ConversionFailedException(string message, int page, Exception innerException = null) :
            base(message, innerException) =>
            Page = page;
    }
}
