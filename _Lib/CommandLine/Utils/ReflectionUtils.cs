using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace CommandLine.Utils;

public static class ReflectionUtils
{
    public static void SetDefaultValues(object obj, Func<PropertyInfo, bool>? propertyFilter = null)
    {
        ForEachPropertyInfo(obj, SetFilteredDefaultValue);

        void SetFilteredDefaultValue(PropertyInfo propertyInfo)
        {
            if (propertyFilter is null || propertyFilter(propertyInfo))
            {
                SetDefaultValue(obj, propertyInfo);
            }
        }
    }

    public static TypeConverter GetTypeConverter(PropertyInfo propertyInfo)
    {
        TypeConverter? typeConverter = null;

        var typeConverterAttribute = (TypeConverterAttribute?)Attribute.GetCustomAttribute(propertyInfo, typeof(TypeConverterAttribute));
        if (typeConverterAttribute is not null)
        {
            var converterType = Type.GetType(typeConverterAttribute.ConverterTypeName);
            if (converterType is not null)
            {
                typeConverter = (TypeConverter?)Activator.CreateInstance(converterType);
            }
        }

        return typeConverter ?? TypeDescriptor.GetConverter(propertyInfo.PropertyType);
    }

    public static void SetDefaultValue(object obj, PropertyInfo propertyInfo)
    {
        var defaultValueAttribute = propertyInfo.FirstOrDefaultAttribute<DefaultValueAttribute>();
        if (defaultValueAttribute is not null)
        {
            propertyInfo.SetValue(obj, GetDefaultValue(propertyInfo), null);
        }
    }

    private static object? GetDefaultValue(PropertyInfo propertyInfo)
    {
        var defaultValueAttribute = propertyInfo.FirstOrDefaultAttribute<DefaultValueAttribute>();
        if (defaultValueAttribute is not null)
        {
            return defaultValueAttribute.Value is string str
                     ? GetTypeConverter(propertyInfo).ConvertFromInvariantString(str)
                     : defaultValueAttribute.Value;
        }

        var type = propertyInfo.PropertyType;
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    public static void ForEachPropertyInfo(object optionsObject, Action<PropertyInfo> propertyInfoAction) =>
        ForEachPropertyInfo(optionsObject, pi => { propertyInfoAction(pi); return true; });

    public static bool ForEachPropertyInfo(object optionsObject, Func<PropertyInfo, bool> propertyInfoAction) =>
        optionsObject.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).Aggregate(true, (r, pi) => propertyInfoAction(pi) && r);

    extension(MemberInfo memberInfo)
    {
        private IEnumerable<T> GetCustomAttributes<T>(bool inherit = true) where T : Attribute =>
            memberInfo.GetCustomAttributes(typeof(T), inherit).OfType<T>();

        public T? FirstOrDefaultAttribute<T>() where T : Attribute =>
            memberInfo.GetCustomAttributes<T>().FirstOrDefault();

        // ReSharper disable UnusedMember.Global

        public bool HasAttribute<T>() where T : Attribute =>
            FirstOrDefaultAttribute<T>(memberInfo) is not null;

        public T FirstOrNewAttribute<T>() where T : Attribute, new () =>
            FirstOrDefaultAttribute<T>(memberInfo) ?? new T();

        public T FirstOrNewAttribute<T>(Func<T> activator) where T : Attribute =>
            FirstOrDefaultAttribute<T>(memberInfo) ?? activator();
    }

    public static string GetPropertyName(Expression<Func<object?>> propertyExpression) =>
        (propertyExpression.Body is UnaryExpression unaryExpression
            ? (MemberExpression) unaryExpression.Operand
            : (MemberExpression) propertyExpression.Body
        ).Member.Name;

    // ReSharper restore UnusedMember.Global

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "<IsReadOnly>k__BackingField")]
    private static extern ref bool IsReadOnlyField(ReadOnlyAttribute readOnlyAttribute);

    public static void SetReadOnly<T>(bool readOnly, string propertyName)
    {
        var descriptor = TypeDescriptor.GetProperties(typeof(T))[propertyName];

        if (!(descriptor?.Attributes[typeof(ReadOnlyAttribute)] is ReadOnlyAttribute readOnlyAttribute))
        {
            return;
        }

        IsReadOnlyField(readOnlyAttribute) = readOnly;
    }
}
