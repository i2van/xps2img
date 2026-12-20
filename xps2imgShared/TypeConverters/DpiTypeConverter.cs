using System.ComponentModel;

using Xps2Img.Shared.CommandLine;

namespace Xps2Img.Shared.TypeConverters
{
    public class DpiTypeConverter : NullableIntTypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) =>
            true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) =>
            new StandardValuesCollection(Options.Defaults.DpiValues);
    }
}
