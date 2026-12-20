using System;

namespace CommandLine
{
    [Flags]
    public enum OptionFlags
    {
        Internal                    = 0b_0001,
        Ignore                      = 0b_0010,
        NoValidation                = 0b_0100,
        NoDefaultValueDescription   = 0b_1000
    }
}