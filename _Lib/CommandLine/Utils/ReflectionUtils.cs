using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;

namespace CommandLine.Utils
{
    public static class ReflectionUtils
    {
        public static void SetDefaultValues(object obj, Func<PropertyInfo, bool> propertyFilter = null)
        {
            ForEachPropertyInfo(obj, SetFilteredDefaultValue);

            void SetFilteredDefaultValue(PropertyInfo propertyInfo)
            {
                if (propertyFilter == null || propertyFilter(propertyInfo))
                {
                    SetDefaultValue(obj, propertyInfo);
                }
            }
        }

        public static TypeConverter GetTypeConverter(PropertyInfo propertyInfo)
        {
            TypeConverter typeConverter = null;

            var typeConverterAttribute = (TypeConverterAttribute)Attribute.GetCustomAttribute(propertyInfo, typeof(TypeConverterAttribute));
            if (typeConverterAttribute != null)
            {
                var converterType = Type.GetType(typeConverterAttribute.ConverterTypeName);
                if (converterType != null)
                {
                    typeConverter = (TypeConverter)Activator.CreateInstance(converterType);
                }
            }

            return typeConverter ?? TypeDescriptor.GetConverter(propertyInfo.PropertyType);
        }

        public static void SetDefaultValue(object obj, PropertyInfo propertyInfo)
        {
            var defaultValueAttribute = propertyInfo.FirstOrDefaultAttribute<DefaultValueAttribute>();
            if (defaultValueAttribute != null)
            {
                propertyInfo.SetValue(obj, GetDefaultValue(propertyInfo), null);
            }
        }

        public static object GetDefaultValue(PropertyInfo propertyInfo)
        {
            var defaultValueAttribute = propertyInfo.FirstOrDefaultAttribute<DefaultValueAttribute>();
            if (defaultValueAttribute != null)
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

        public static IEnumerable<T> GetCustomAttributes<T>(this MemberInfo memberInfo, bool inherit = true) where T : Attribute =>
            memberInfo.GetCustomAttributes(typeof(T), inherit).OfType<T>();

        public static T FirstOrDefaultAttribute<T>(this MemberInfo memberInfo) where T : Attribute =>
            memberInfo.GetCustomAttributes<T>().FirstOrDefault();

        // ReSharper disable UnusedMember.Global

        public static bool HasAttribute<T>(this MemberInfo memberInfo) where T : Attribute =>
            FirstOrDefaultAttribute<T>(memberInfo) != null;

        public static T FirstOrNewAttribute<T>(this MemberInfo memberInfo) where T : Attribute, new () =>
            FirstOrDefaultAttribute<T>(memberInfo) ?? new T();

        public static T FirstOrNewAttribute<T>(this MemberInfo memberInfo, Func<T> activator) where T : Attribute =>
            FirstOrDefaultAttribute<T>(memberInfo) ?? activator();

        public static string GetPropertyName(Expression<Func<object>> propertyExpression) =>
            (propertyExpression.Body is UnaryExpression unaryExpression
                ? (MemberExpression) unaryExpression.Operand
                : (MemberExpression) propertyExpression.Body
            ).Member.Name;

        public static T DeepClone<T>(this T obj)
        {
            using (var memoryStream = new MemoryStream())
            {
                var binaryFormatter = new BinaryFormatter();

                binaryFormatter.Serialize(memoryStream, obj);
                memoryStream.Position = 0;

                return (T)binaryFormatter.Deserialize(memoryStream);
            }
        }

        // ReSharper restore UnusedMember.Global

        public static void SetReadOnly<T>(bool readOnly, string propertyName)
        {
            var descriptor = TypeDescriptor.GetProperties(typeof(T))[propertyName];

            if (!(descriptor?.Attributes[typeof(ReadOnlyAttribute)] is ReadOnlyAttribute readOnlyAttribute))
            {
                return;
            }

            readOnlyAttribute.GetType().GetField("isReadOnly", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(readOnlyAttribute, readOnly);
        }
    }
}
