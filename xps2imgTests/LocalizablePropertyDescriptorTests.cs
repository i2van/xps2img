using System.ComponentModel;
using System.Threading.Tasks;

using Xps2Img.Shared.Localization;
using Xps2Img.Shared.Resources;

namespace Xps2ImgTests
{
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
        public async Task ResetValue_RestoresStringDefaultValueConvertedToEnum()
        {
            var settings = new Settings { Mode = Mode.First };
            var descriptor = CreateModeDescriptor();

            await Assert.That(descriptor.CanResetValue(settings)).IsTrue();

            descriptor.ResetValue(settings);

            await Assert.That(settings.Mode).IsEqualTo(Mode.Second);
            await Assert.That(descriptor.CanResetValue(settings)).IsFalse();
        }

        [Test]
        public async Task ShouldSerializeValue_ComparesWithStringDefaultValueConvertedToEnum()
        {
            var descriptor = CreateModeDescriptor();

            await Assert.That(descriptor.ShouldSerializeValue(new Settings { Mode = Mode.Second })).IsFalse();
            await Assert.That(descriptor.ShouldSerializeValue(new Settings { Mode = Mode.First })).IsTrue();
        }
    }
}
