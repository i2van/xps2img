using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

using CommandLine;

namespace Xps2Img.Shared.CommandLine
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public partial class Options
    {
        [Option(ShortOptionType.None3, Flags = OptionFlags.Internal)]
        [Browsable(false)]
        public virtual string Internal { get; set; }

        [Browsable(false)]
        public bool HasInternal =>
            !string.IsNullOrEmpty(Internal);

        [Browsable(false)]
        public string InternalCancelEventName =>
            GetInternalParameterAt(0);

        [Browsable(false)]
        public string InternalParentAppMutexName =>
            GetInternalParameterAt(1);

        [Browsable(false)]
        public CultureInfo InternalCulture =>
            HasInternal
                ? CultureInfo.GetCultureInfo(Convert.ToInt32(GetInternalParameterAt(2), CultureInfo.InvariantCulture))
                : CultureInfo.InvariantCulture;

        protected const char InternalParametersSeparator = '-';

        private IEnumerable<string> InternalParameters =>
            Internal.Split(InternalParametersSeparator);

        private string GetInternalParameterAt(int index) =>
            InternalParameters.Skip(index).First();

        private static int IntToString(string value) =>
            int.Parse(value, CultureInfo.InvariantCulture);
    }
}
