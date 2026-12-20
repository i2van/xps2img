using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;

using CommandLine.Utils;

using Xps2Img.Shared.Attributes.Options;

namespace Xps2ImgUI.Attributes.OptionsHolder
{
    public class OptionsHolder<T> where T: class
    {
        private List<BaseOptionAttribute> _optionAttributes;

        private T _optionsObject;

        public T OptionsObject
        {
            get => _optionsObject;
            set => SetOptionsObject(value);
        }

        private void SetOptionsObject(T optionsObject)
        {
            var optionAttributes = new List<BaseOptionAttribute>();

            ReflectionUtils.ForEachPropertyInfo(optionsObject, AddToOptionAttributes);

            _optionAttributes = optionAttributes;
            _optionsObject = optionsObject;

            OptionsObjectChanged?.Invoke(this, EventArgs.Empty);

            void AddToOptionAttributes(PropertyInfo propertyInfo)
            {
                var optionAttribute = propertyInfo.FirstOrDefaultAttribute<BaseOptionAttribute>();
                if (optionAttribute != null)
                {
                    optionAttribute.PropertyInfo = propertyInfo;
                    optionAttributes.Add(optionAttribute);
                }
            }
        }

        public string FormatCommandLine(bool exceptionIfNoRequired, bool includeFiltered, string[] optionsToExclude) =>
            OptionsFormatter.FormatCommandLine(exceptionIfNoRequired, includeFiltered, OptionsObject, _optionAttributes, optionsToExclude);

        public string FirstRequiredPropertyName
        {
            get
            {
                var requiredAttribute = _optionAttributes.FirstOrDefault(a => a.IsRequired);
                return requiredAttribute != null && string.IsNullOrEmpty(OptionsFormatter.GetOptionValue(false, false, requiredAttribute, OptionsObject)) ? requiredAttribute.Name : string.Empty;
            }
        }

        public event EventHandler OptionsObjectChanged;
    }
}
