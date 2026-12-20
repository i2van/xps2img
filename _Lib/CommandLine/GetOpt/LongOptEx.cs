using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

using CommandLine.Interfaces;
using CommandLine.Utils;

using Gnu.Getopt;

namespace CommandLine.GetOpt
{
    internal class LongOptEx : LongOpt
    {
        private const string Unnamed = "UnnamedE7CD7C04EA3D40178BBB8AB31CE75FDA";

        public static string GetLongName(string name)
        {
            var attrName = string.Empty;
            Array.ForEach(name.ToCharArray(), c => attrName += char.IsUpper(c) ? (string.IsNullOrEmpty(attrName) ? "" : "-") + char.ToLower(c).ToString(CultureInfo.InvariantCulture) : c.ToString(CultureInfo.InvariantCulture));
            return attrName;
        }

        public LongOptEx(string description, bool isRequired) :
            this(description, Unnamed, ShortOptionType.Auto, isRequired ? ArgumentExpectancy.Required : ArgumentExpectancy.Optional)
        {
        }

        // ReSharper disable once UnusedMember.Global
        public LongOptEx(string description, ArgumentExpectancy hasArg) :
            this(description, string.Empty, hasArg)
        {
        }

        public LongOptEx(string description, string name, ArgumentExpectancy hasArg = ArgumentExpectancy.Required) :
            this(description, name, ShortOptionType.Auto, hasArg)
        {
        }

        public LongOptEx(string description, string name, char shortOption, ArgumentExpectancy hasArg = ArgumentExpectancy.Required) :
            base(name, (Argument)hasArg, null,
                name == Unnamed ? ShortOptionType.Auto :
                  shortOption != ShortOptionType.Auto ? shortOption :
                    string.IsNullOrEmpty(name) ? ShortOptionType.Auto : char.ToLower(name[0])) =>
            Description = description;

        public void SetPropertyValue(string value, Action<LongOptEx, string> validationErrorAction = null)
        {
            try
            {
                if (value != null)
                {
                    Validator?.Validate(value);
                }

                var propertyInfo = BoundObject.GetType().GetProperty(BoundPropertyName);
                var typeConverter = ReflectionUtils.GetTypeConverter(propertyInfo);

                propertyInfo?.SetValue(BoundObject, typeConverter.ConvertFromInvariantString(IsFlag ? "true" : value ?? DefaultValue), null);
            }
            catch (Exception ex)
            {
                validationErrorAction?.Invoke(this, ex.Message);
            }
        }

        public object GetPropertyValue()
        {
            var propertyInfo = BoundObject.GetType().GetProperty(BoundPropertyName);
            var propertyValue = propertyInfo?.GetValue(BoundObject, null);
            return propertyValue;
        }

        public string Description { get; set; }
        public string DescriptionKey { get; set; }

        public bool HasDescription => !string.IsNullOrEmpty(Description);
        public bool HasDescriptionKey => !string.IsNullOrEmpty(DescriptionKey);

        public string BoundPropertyName { get; set; }

        public string DisplayName => IsUnnamed && !string.IsNullOrEmpty(BoundPropertyName) ? GetLongName(BoundPropertyName) : Name;
        public string DisplayArgName => Name.Split('-').Last();

        public object BoundObject { get; set; }

        internal IValidator Validator { get; set; }

        public string DefaultValue { get; set; }
        public bool HasDefaultValue => !string.IsNullOrEmpty(DefaultValue);

        public TypeConverter TypeConverter { get; set; }
        public bool IsEnum => TypeConverter is EnumConverter;

        public bool IsShortOptionAuto => Val == ShortOptionType.Auto;
        public bool IsShortOptionNone => Val < ShortOptionType.Auto;
        public bool HasShortOption => !IsShortOptionAuto && !IsShortOptionNone;

        public bool IsUnnamed => Name == Unnamed;
        public bool IsNamed => !IsUnnamed;

        public bool IsFlag => HasArg == (Argument)ArgumentExpectancy.No;
        public bool IsRequired => HasArg == (Argument)ArgumentExpectancy.Required;
        public bool IsOptional => HasArg == (Argument)ArgumentExpectancy.Optional;

        public bool IsInternal { get; set; }
        public bool IsNoDefaultValueDescription { get; set; }

        public string ShortOptionToString() { return HasShortOption ? $"-{Convert.ToChar(Val)}" : string.Empty; }
        public string LongOptionToString() { return $"--{Name}"; }

        public string OptionNameToString() { return IsUnnamed ? DisplayName : string.Format(HasShortOption ? "{0}, {1}" : "{1}", ShortOptionToString(), LongOptionToString()); }

        public override string ToString()
        {
            var propertyValue = GetPropertyValue();
            var propertyValueFormatted = FormatParam(propertyValue);

            // Unnamed
            if (IsUnnamed)
            {
                return propertyValueFormatted;
            }

            // Named.
            var optionName = HasShortOption ? ShortOptionToString() : LongOptionToString();

            if (IsFlag)
            {
                return Convert.ToBoolean(propertyValue) ? optionName : string.Empty;
            }

            if ((IsRequired || IsOptional) && propertyValue == null)
            {
                return string.Empty;
            }

            return $"{optionName}{(HasShortOption ? IsOptional ? "" : " " : "=")}{propertyValueFormatted}";

            string FormatParam(object x) =>
                x == null
                    ? string.Empty
                    : $"\"{TypeConverter.ConvertToInvariantString(x)}\"";
        }

        public string FormatOptional(string text) => string.Format(IsRequired ? "{0}" : "[{0}]", text);
    }
}
