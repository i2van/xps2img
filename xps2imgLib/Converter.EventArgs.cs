using System;

namespace Xps2ImgLib;

public partial class Converter
{
    public sealed class ProgressEventArgs : EventArgs
    {
        public string FullFileName { get; }
        public State ConverterState { get; }

        internal ProgressEventArgs(string fullFileName, State converterState)
        {
            FullFileName = fullFileName;
            ConverterState = converterState;
        }
    }

    public sealed class ErrorEventArgs : EventArgs
    {
        public Exception Exception { get; }

        internal ErrorEventArgs(Exception exception)
        {
            Exception = exception;
        }
    }
}
