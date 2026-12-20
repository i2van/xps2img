using System.ComponentModel;

using NUnit.Framework;

using FluentAssertions;

using Xps2Img.Shared.Localization;
using Xps2Img.Shared.Resources;

namespace Xps2ImgTests
{
    [TestFixture]
    public class LocalizablePropertyDescriptorTests
    {
        public enum Mode
        {
            First,
            Second
        }

        private class Settings
        {
            [DefaultValue("Second")]
            public Mode Mode { get; set; }
        }

        private static LocalizablePropertyDescriptor CreateModeDescriptor() =>
            new LocalizablePropertyDescriptor(typeof(Strings), TypeDescriptor.GetProperties(typeof(Settings))["Mode"], DefaultLocalizablePropertyDescriptorStrategy.Instance);

        [Test]
        public void ResetValue_RestoresStringDefaultValueConvertedToEnum()
        {
            var settings = new Settings { Mode = Mode.First };
            var descriptor = CreateModeDescriptor();

            descriptor.CanResetValue(settings).Should().BeTrue();

            descriptor.ResetValue(settings);

            settings.Mode.Should().Be(Mode.Second);
            descriptor.CanResetValue(settings).Should().BeFalse();
        }
    }
}
