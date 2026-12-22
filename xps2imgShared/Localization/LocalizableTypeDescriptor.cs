using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

using CommandLine.Strings;

namespace Xps2Img.Shared.Localization;

public class LocalizableTypeDescriptor : CustomTypeDescriptor
{
    private readonly ILocalizablePropertyDescriptorStrategy _localizablePropertyDescriptorStrategy;
    private readonly StringsSource _stringsSource;

    public LocalizableTypeDescriptor(ICustomTypeDescriptor? parentCustomTypeDescriptor, Type stringsSourceType, ILocalizablePropertyDescriptorStrategy localizablePropertyDescriptorStrategy)
        : base(parentCustomTypeDescriptor)
    {
        _localizablePropertyDescriptorStrategy = localizablePropertyDescriptorStrategy;
        _stringsSource = new StringsSource(stringsSourceType);
    }

    private List<LocalizablePropertyDescriptor> CustomPropertyDescriptors
    {
        get
        {
            if (!field.Any())
            {
                // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
                foreach (PropertyDescriptor propertyDescriptor in base.GetProperties())
                {
                    if (propertyDescriptor is LocalizablePropertyDescriptor)
                    {
                        continue;
                    }

                    var customPropertyDescriptor = new LocalizablePropertyDescriptor(_stringsSource.Type, propertyDescriptor, _localizablePropertyDescriptorStrategy);
                    field.Add(customPropertyDescriptor);
                }
            }
            return field;
        }
    } = [];

    public override PropertyDescriptorCollection GetProperties() =>
        new PropertyDescriptorCollection(CustomPropertyDescriptors.Cast<PropertyDescriptor>().ToArray());

    public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes) =>
        new PropertyDescriptorCollection(CustomPropertyDescriptors.FindAll(pd => pd.Attributes.Contains(attributes)).Cast<PropertyDescriptor>().ToArray());
}
