using System;
using System.ComponentModel;
using System.Globalization;

using CommandLine;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Localization;

using UIOption = Xps2Img.Shared.Attributes.Options.OptionAttribute;

namespace Xps2ImgUI.Model;

// ReSharper disable once InconsistentNaming
public sealed class UIOptions : Options, ICustomTypeDescriptor
{
    private readonly FilterableCustomTypeDescriptor _facade;

    public UIOptions() =>
        _facade = new FilterableCustomTypeDescriptor(this);

    public void Adjust() =>
        PreferDpiOverSize = !RequiredSize.HasValue;

    private static string GetGuidNamePart() => Guid.NewGuid().ToString().Substring(0, 8);
    private static string JoinInternalParameters(string s1, string s2) => string.Join(InternalParametersSeparator.ToString(), s1, s2);

    private static readonly string CancelObjectIdsStatic = JoinInternalParameters(GetGuidNamePart(), GetGuidNamePart());

    [UIOption(Names.Internal)]
    public override string? Internal
    {
        get => JoinInternalParameters(CancelObjectIdsStatic, LocalizationManager.CurrentUICulture.LCID.ToString(CultureInfo.InvariantCulture));
        set { }
    }

    // Attributes of the overridden property are not inherited. Option is accepted but has no effect.
    [Option(ShortOptions.SilentMode, ArgumentExpectancy.No)]
    public override bool Silent
    {
        get => false;
        set { }
    }

#if !DEBUG
    // Option is not registered intentionally: batch should reject it rather than write files.
    public override bool Test
    {
        get => false;
        set { }
    }
#endif

    #region ICustomTypeDescriptor

    public AttributeCollection GetAttributes() => _facade.GetAttributes();
    public string? GetClassName() => _facade.GetClassName();
    public string? GetComponentName() => _facade.GetComponentName();
    public TypeConverter? GetConverter() => _facade.GetConverter();
    public EventDescriptor? GetDefaultEvent() => _facade.GetDefaultEvent();
    public PropertyDescriptor? GetDefaultProperty() => _facade.GetDefaultProperty();
    public object? GetEditor(Type editorBaseType) => _facade.GetEditor(editorBaseType);
    public EventDescriptorCollection GetEvents() => _facade.GetEvents();
    public EventDescriptorCollection GetEvents(Attribute[]? attributes) => _facade.GetEvents(attributes);
    public PropertyDescriptorCollection GetProperties() => _facade.GetProperties();
    public PropertyDescriptorCollection GetProperties(Attribute[]? attributes) => _facade.GetProperties(attributes);
    public object? GetPropertyOwner(PropertyDescriptor? pd) => _facade.GetPropertyOwner(pd);

#endregion
}
