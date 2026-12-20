using System;

namespace Xps2ImgLib
{
    public partial class Converter
    {
        public class ProgressEventArgs : EventArgs
        {
            public string FullFileName { get; }
            public State ConverterState { get; }

            public ProgressEventArgs(string fullFileName, State converterState)
            {
                FullFileName = fullFileName;
                ConverterState = converterState;
            }
        }

        public class ErrorEventArgs : EventArgs
        {
            public Exception Exception { get; }

            public ErrorEventArgs(Exception exception)
            {
                Exception = exception;
            }
        }
    }
}
