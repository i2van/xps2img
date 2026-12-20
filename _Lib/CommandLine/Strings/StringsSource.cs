using System;
using System.Reflection;

namespace CommandLine.Strings
{
    public class StringsSource
    {
        public Type Type { get; }

        public StringsSource(Type type) => Type = type;

        public string GetString(string key) =>
            (string)Type.GetProperty(key, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetGetMethod(true).Invoke(null, null) ?? key;
    }
}
