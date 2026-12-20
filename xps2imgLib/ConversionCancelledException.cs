using System;

namespace Xps2ImgLib
{
    [Serializable]
    public class ConversionCancelledException : ConversionException
    {
        public ConversionCancelledException()
        {
        }

        public ConversionCancelledException(string message)
            : base(message)
        {
        }

        public ConversionCancelledException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
