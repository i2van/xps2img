using System;

namespace Xps2Img.Shared.Attributes.UI
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
    public class DynamicPropertyFilterAttribute : Attribute
    {
        public string PropertyName { get; }
        public object ShowOn { get; }

        public DynamicPropertyFilterAttribute(string propertyName, object showOn)
        {
            PropertyName = propertyName;
            ShowOn = showOn;
        }

        public override object TypeId => this;
    }
}
