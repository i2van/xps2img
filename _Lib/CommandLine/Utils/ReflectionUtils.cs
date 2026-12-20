using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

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

        public static T DeepClone<T>(this T obj) =>
            (T)DeepCloneObject(obj, new Dictionary<object, object>(ReferenceEqualityComparer.Instance));

        private static readonly MethodInfo MemberwiseCloneMethod = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static object DeepCloneObject(object obj, IDictionary<object, object> clones)
        {
            if (obj == null || obj is string || obj.GetType().IsValueType)
            {
                return obj;
            }

            if (clones.TryGetValue(obj, out var existingClone))
            {
                return existingClone;
            }

            switch (obj)
            {
                case Array array:
                    var clonedArray = Array.CreateInstance(array.GetType().GetElementType(), array.Length);
                    clones[obj] = clonedArray;
                    for (var i = 0; i < array.Length; i++)
                    {
                        clonedArray.SetValue(DeepCloneObject(array.GetValue(i), clones), i);
                    }
                    return clonedArray;

                case IList list:
                    var clonedList = (IList)Activator.CreateInstance(obj.GetType());
                    clones[obj] = clonedList;
                    foreach (var item in list)
                    {
                        clonedList.Add(DeepCloneObject(item, clones));
                    }
                    return clonedList;
            }

            var clone = MemberwiseCloneMethod.Invoke(obj, null);
            clones[obj] = clone;

            for (var type = obj.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!field.FieldType.IsValueType)
                    {
                        field.SetValue(clone, DeepCloneObject(field.GetValue(obj), clones));
                    }
                }
            }

            return clone;
        }

        // ReSharper restore UnusedMember.Global

        private static readonly FieldInfo ReadOnlyBackingField =
            typeof(ReadOnlyAttribute).GetField("isReadOnly", BindingFlags.NonPublic | BindingFlags.Instance) ??
            typeof(ReadOnlyAttribute).GetField("<IsReadOnly>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);

        public static void SetReadOnly<T>(bool readOnly, string propertyName)
        {
            var descriptor = TypeDescriptor.GetProperties(typeof(T))[propertyName];

            if (!(descriptor?.Attributes[typeof(ReadOnlyAttribute)] is ReadOnlyAttribute readOnlyAttribute))
            {
                return;
            }

            ReadOnlyBackingField?.SetValue(readOnlyAttribute, readOnly);
        }
    }
}
