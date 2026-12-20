using System;
using System.ComponentModel;
using System.Reflection;

using CommandLine.Utils;

namespace Xps2Img.Shared.Attributes.Options
{
    [AttributeUsage(AttributeTargets.Property)]
    public class BaseOptionAttribute : Attribute
    {
        public string Name { get; set; }
        public bool AlwaysFormat { get; set; }

        public bool IsArgRequired { get; }
        public bool IsRequired { get; }
        public bool IsNamed { get; }
        public bool IsUnnamed { get; }
        public bool IsLongName { get; }

        private PropertyInfo _propertyInfo;

        private static readonly char[] ObligatoryMark = { '*' };

        // ReSharper disable once UnusedMember.Global
        public PropertyInfo PropertyInfo
        {
            get => _propertyInfo;

            set
            {
                _propertyInfo = value;
                if (!string.IsNullOrEmpty(Name))
                {
                    return;
                }

                Name = _propertyInfo.Name;

                var displayNameAttribute = _propertyInfo.FirstOrDefaultAttribute<DisplayNameAttribute>();
                if (displayNameAttribute != null)
                {
                    Name = displayNameAttribute.DisplayName.TrimEnd(ObligatoryMark);
                    return;
                }

                var descriptionAttribute = _propertyInfo.FirstOrDefaultAttribute<DescriptionAttribute>();
                if (descriptionAttribute != null)
                {
                    Name = descriptionAttribute.Description;
                }
            }
        }

        public BaseOptionAttribute(bool isRequired, string name, bool isArgRequired = true)
        {
            Name = name ?? string.Empty;
            IsRequired = isRequired;
            IsArgRequired = isArgRequired;
            IsUnnamed = string.IsNullOrEmpty(Name);
            IsNamed = !IsUnnamed;
            IsLongName = IsNamed && Name.Length > 1;
        }
    }
}
