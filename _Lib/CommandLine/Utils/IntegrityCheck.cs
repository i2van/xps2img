using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;

using CommandLine.GetOpt;

namespace CommandLine.Utils
{
    internal static class IntegrityCheck
    {
        [Conditional("DEBUG")]
        public static void Perform(Type optionsObjectType, IList<LongOptEx> longOpts)
        {
            var errors = new List<string>();

            LongOptEx unnamedOptionalOption = null;

            for (var i = 0; i < longOpts.Count; i++)
            {
                var longOptEx = longOpts[i];
                var isUnnamed = longOptEx.IsUnnamed;

                if (longOptEx.TypeConverter == null)
                {
                    errors.Add($"'TypeConverter' should not be 'null' for option {FormatLongOptEx(longOptEx)}");
                }

                if (longOptEx.BoundObject == null)
                {
                    errors.Add($"'BoundObject' should not be 'null' for option {FormatLongOptEx(longOptEx)}");
                }

                // Unnamed property.
                if (isUnnamed)
                {
                    if (longOptEx.HasShortOption)
                    {
                        errors.Add($"'Val' should not be set for unnamed option {FormatLongOptEx(longOptEx)}");
                    }

                    // Unnamed required order.
                    if (longOptEx.IsRequired)
                    {
                        if (unnamedOptionalOption != null)
                        {
                            errors.Add($"Unnamed required option {FormatLongOptEx(longOptEx)} should be specified before unnamed optional option {FormatLongOptEx(unnamedOptionalOption)}");
                        }
                    }
                    else
                    {
                        unnamedOptionalOption = longOptEx;
                    }
                }

                // Named property.
                if (string.IsNullOrEmpty(longOptEx.Name))
                {
                    errors.Add($"'Name' is not set for {FormatLongOptEx(longOptEx)}");
                }

                if (!isUnnamed && longOptEx.IsShortOptionAuto)
                {
                    errors.Add($"'Val' is not set for {FormatLongOptEx(longOptEx)}");
                }

                if (string.IsNullOrEmpty(longOptEx.BoundPropertyName))
                {
                    errors.Add($"'BoundPropertyName' is not set for {FormatLongOptEx(longOptEx)}");
                }
                else
                {
                    // Property access.
                    var propertyInfo = optionsObjectType.GetProperty(longOptEx.BoundPropertyName, BindingFlags.Instance | BindingFlags.Public);

                    if (propertyInfo == null)
                    {
                        errors.Add($"Property '{longOptEx.BoundPropertyName}' either does not exist in class '{optionsObjectType.Name}' or non-public or static. Valid property declaration is: public PropName {{ get; set; }}");
                    }
                    else
                    {
                        if (propertyInfo.GetGetMethod() == null || propertyInfo.GetSetMethod() == null)
                        {
                            errors.Add($"Public {(propertyInfo.GetSetMethod() == null ? "setter" : "getter")} should be specified for property '{optionsObjectType.Name}.{propertyInfo.Name}'");
                        }
                    }
                }

                // Values uniqueness check.
                for (var j = i + 1; j < longOpts.Count; j++)
                {
                    var longOptExInt = longOpts[j];

                    if (!isUnnamed && longOptEx.Name == longOptExInt.Name)
                    {
                        errors.Add($"'Name' is identical for {FormatLongOptEx(longOptEx)} and {FormatLongOptEx(longOptExInt)}");
                    }

                    if (!isUnnamed && longOptEx.Val == longOptExInt.Val)
                    {
                        errors.Add($"'Val' is identical for {FormatLongOptEx(longOptEx)} and {FormatLongOptEx(longOptExInt)}");
                    }

                    if (longOptEx.BoundPropertyName == longOptExInt.BoundPropertyName)
                    {
                        errors.Add($"'BoundPropertyName' is identical for {FormatLongOptEx(longOptEx)} and {FormatLongOptEx(longOptExInt)}");
                    }
                }
            }

            if (errors.Any())
            {
                throw new ArgumentException(string.Join(Environment.NewLine, errors.ToArray()));
            }

            string FormatLongOptEx(LongOptEx longOptEx) =>
                string.Format(longOptEx.IsUnnamed ? "{{ BoundPropertyName: \"{2}\" }}" : "{{ Name: \"{0}\", Val: '{1}', BoundPropertyName: \"{2}\" }}", longOptEx.Name, longOptEx.Val >= ' ' ? ((char)longOptEx.Val).ToString(CultureInfo.InvariantCulture) : $"0x{longOptEx.Val,2:X}", longOptEx.BoundPropertyName);
        }
    }
}
