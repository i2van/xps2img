using System;

namespace Xps2ImgLib
{
    [Serializable]
    public class ConversionException : Exception
    {
        public ConversionException()
        {
        }

        public ConversionException(string message) :
            base(message)
        {
        }

        public ConversionException(string message, Exception innerException) :
            base(message, innerException)
        {
        }
    }
}
