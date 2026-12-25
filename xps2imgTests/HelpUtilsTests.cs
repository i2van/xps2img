using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgTests;

public sealed class HelpUtilsTests
{
    // Check boxes cannot have invalid value.
    [Test]
    [Arguments(typeof(UIOptions))]
    [Arguments(typeof(Preferences))]
    public async Task GetPropertyTopic_IsKnownForPropertiesWithValidation(Type type)
    {
        string[] withoutTopic =
        [
            .. TypeDescriptor.GetProperties(type)
                .Cast<PropertyDescriptor>()
                .Where(static p => p.IsBrowsable && p.PropertyType != typeof(bool))
                .Select(static p => p.Name)
                .Where(static name => HelpUtils.GetPropertyTopic(name) is null)
        ];

        await Assert.That(withoutTopic).IsEmpty();
    }

    [Test]
    public async Task GetPropertyTopic_IsNullForUnknownProperty()
    {
        await Assert.That(HelpUtils.GetPropertyTopic("Unknown")).IsNull();
        await Assert.That(HelpUtils.GetPropertyTopic(null)).IsNull();
    }
}
