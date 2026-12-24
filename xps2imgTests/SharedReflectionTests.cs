using System.Threading.Tasks;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Utils;
using Xps2Img.Shared.Utils.System;

using Xps2ImgLib;

using Xps2ImgUI.Model;

#if DEBUG
using System.Diagnostics;

using Xps2Img.Shared.Diagnostics;

using Xps2ImgUI.Settings;
#endif

namespace Xps2ImgTests;

public sealed class SharedReflectionTests
{
    [Test]
    public async Task AssemblyInfo_ReadsEntryAssemblyAttributes()
    {
        await Assert.That(AssemblyInfo.Company).IsEqualTo("https://github.com/i2van/xps2img");
        await Assert.That(AssemblyInfo.Trademark).IsEmpty();
    }

    private sealed class Sample
    {
        public string Public => "public";
        internal string Internal => "internal";
    }

    [Test]
    public async Task GetPropertyValue_ReadsProperty()
    {
        var sample = new Sample();

        await Assert.That(ReflectionUtils.GetPropertyValue<string>(sample, nameof(Sample.Internal))).IsEqualTo("internal");
        await Assert.That(ReflectionUtils.GetPropertyValue<string>(sample, nameof(Sample.Public), false)).IsEqualTo("public");
        await Assert.That(ReflectionUtils.GetPropertyValue<string>(sample, "Missing")).IsNull();
    }

    [Test]
    [Arguments(ImageType.Png, false)]
    [Arguments(ImageType.Jpeg, true)]
    public async Task GetProperties_FiltersDependentOption(ImageType fileType, bool isVisible)
    {
        var options = new UIOptions { FileType = fileType };

        await Assert.That(options.GetProperties()[Options.Properties.JpegQuality] is not null).IsEqualTo(isVisible);
    }

#if DEBUG
    private sealed class FailListener : TraceListener
    {
        public int Count { get; private set; }

        public override void Fail(string? message, string? detailMessage) => Count++;
        public override void Write(string? message) { }
        public override void WriteLine(string? message) { }
    }

    private static class MissingProperties
    {
        public const string Missing = "Missing";
    }

    private static int CountFailures<T>(System.Type propertiesClassType) where T : class
    {
        TraceListener[] listeners = [.. System.Linq.Enumerable.Cast<TraceListener>(Trace.Listeners)];
        using var failListener = new FailListener();

        Trace.Listeners.Clear();
        Trace.Listeners.Add(failListener);
        try
        {
            ValidateProperties.For<T>(propertiesClassType);
            return failListener.Count;
        }
        finally
        {
            Trace.Listeners.Clear();
            Trace.Listeners.AddRange(listeners);
        }
    }

    // Trace listeners are shared.
    [Test]
    [NotInParallel]
    public async Task ValidateProperties_FailsForMissingProperty()
    {
        await Assert.That(CountFailures<Options>(typeof(Options.Properties))).IsEqualTo(0);
        await Assert.That(CountFailures<Preferences>(typeof(Preferences.Properties))).IsEqualTo(0);
        await Assert.That(CountFailures<Options>(typeof(MissingProperties))).IsEqualTo(1);
    }
#endif
}
