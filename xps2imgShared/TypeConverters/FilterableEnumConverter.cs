using System;
using System.ComponentModel;
using System.Linq;

namespace Xps2Img.Shared.TypeConverters
{
    public class FilterableEnumConverter<T> : OptionsEnumConverter<T> where T : Enum
    {
        private readonly T[] _names;

        public FilterableEnumConverter() =>
            _names = Enum.GetValues(typeof(T)).Cast<T>().ToArray();

        protected virtual bool IsValueVisible(T value) =>
            true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) =>
            new StandardValuesCollection(_names.Where(IsValueVisible).ToArray());
    }
}
