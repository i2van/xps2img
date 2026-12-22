using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;

using CommandLine.Utils;

using Xps2Img.Shared.Attributes.Options;

namespace Xps2ImgUI.Attributes.OptionsHolder;

internal sealed class OptionsHolder<T> where T: class
{
    private List<BaseOptionAttribute> _optionAttributes = null!;

    public T OptionsObject
    {
        get;
        set
        {
            var optionAttributes = new List<BaseOptionAttribute>();

            ReflectionUtils.ForEachPropertyInfo(value, AddToOptionAttributes);

            _optionAttributes = optionAttributes;
            field = value;

            OptionsObjectChanged?.Invoke(this, EventArgs.Empty);

            void AddToOptionAttributes(PropertyInfo propertyInfo)
            {
                var optionAttribute = propertyInfo.FirstOrDefaultAttribute<BaseOptionAttribute>();
                if (optionAttribute is not null)
                {
                    optionAttribute.PropertyInfo = propertyInfo;
                    optionAttributes.Add(optionAttribute);
                }
            }
        }
    } = null!;

    public string FormatCommandLine(bool exceptionIfNoRequired, bool includeFiltered, string[]? optionsToExclude) =>
        OptionsFormatter.FormatCommandLine(exceptionIfNoRequired, includeFiltered, OptionsObject, _optionAttributes, optionsToExclude);

    public string FirstRequiredPropertyName
    {
        get
        {
            var requiredAttribute = _optionAttributes.FirstOrDefault(a => a.IsRequired);
            return requiredAttribute is not null && string.IsNullOrEmpty(OptionsFormatter.GetOptionValue(false, false, requiredAttribute, OptionsObject)) ? requiredAttribute.Name : string.Empty;
        }
    }

    public event EventHandler? OptionsObjectChanged;
}
