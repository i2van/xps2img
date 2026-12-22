using System.Collections.Generic;
using System.Linq;

using Gnu.Getopt;

namespace CommandLine.Utils;

internal static class LongOptUtils
{
    extension(IEnumerable<LongOpt> longOpts)
    {
        public string BuildOptString()
        {
            return longOpts.Aggregate(string.Empty,
              (current, longOpt) =>
                current + ((char)longOpt.Val +
                            (longOpt.HasArg == Argument.Required ? ":" :
                                longOpt.HasArg == Argument.Optional ? "::" : string.Empty)));
        }
    }
}
