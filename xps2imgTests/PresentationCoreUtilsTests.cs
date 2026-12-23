using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

using Xps2ImgLib.Utils;

namespace Xps2ImgTests;

// Fails if WPF internals used by the converter are changed.
public sealed class PresentationCoreUtilsTests
{
    private sealed class TestVisual : DrawingVisual
    {
        public TextHintingMode   TextHintingMode   => VisualTextHintingMode;
        public TextRenderingMode TextRenderingMode => VisualTextRenderingMode;
    }

    private static BitmapSource CreateBitmap() =>
        BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4);

    [Test]
    public async Task GetHandle_ReturnsWicHandle()
    {
        var handle = StaThread.Run(static () => CreateBitmap().GetHandle());

        await Assert.That(handle).IsNotEqualTo(IntPtr.Zero);
    }

    private readonly record struct ReferenceCount(int Before, int After);

    [Test]
    public async Task ToSafeHandle_ReleasesHandle()
    {
        var count = StaThread.Run(static () =>
        {
            var bitmap = CreateBitmap();
            var handle = bitmap.GetHandle();

            var before = Marshal.AddRef(handle);
            handle.ToSafeHandle().Dispose();
            var after = Marshal.AddRef(handle);
            Marshal.Release(handle);

            GC.KeepAlive(bitmap);
            return new ReferenceCount(before, after);
        });

        await Assert.That(count.After).IsEqualTo(count.Before);
    }

    [Test]
    public async Task ToSafeHandle_AcceptsZeroHandle() =>
        await Assert.That(static () => IntPtr.Zero.ToSafeHandle().Dispose()).ThrowsNothing();

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task CheckHResult_IgnoresSuccess(int code) =>
        await Assert.That(() => code.CheckHResult()).ThrowsNothing();

    [Test]
    public async Task CheckHResult_ThrowsWpfException()
    {
        const int wicErrorComponentNotFound = unchecked((int)0x88982F50);

        // It would be COMException without the WPF internal method.
        var exception = await Assert.That(static () => wicErrorComponentNotFound.CheckHResult()).Throws<TargetInvocationException>();

        await Assert.That(exception!.InnerException).IsTypeOf<NotSupportedException>();
    }

    private readonly record struct Layout(bool IsValidBefore, bool IsValidAfter);

    [Test]
    public async Task UpdateLayout_ProcessesPendingLayout()
    {
        var layout = StaThread.Run(static () =>
        {
            var element = new Border();
            element.Measure(new Size(10, 10));
            element.Arrange(new Rect(0, 0, 10, 10));
            element.InvalidateMeasure();

            var before = element.IsMeasureValid;
            Dispatcher.CurrentDispatcher.UpdateLayout();
            return new Layout(before, element.IsMeasureValid);
        });

        await Assert.That(layout.IsValidBefore).IsFalse();
        await Assert.That(layout.IsValidAfter).IsTrue();
    }

    private readonly record struct TextModes(TextHintingMode Hinting, TextRenderingMode Rendering);

    [Test]
    public async Task SetTextModes_ChangesVisual()
    {
        var modes = StaThread.Run(static () =>
        {
            var visual = new TestVisual();
            visual.SetTextHintingMode(TextHintingMode.Animated);
            visual.SetTextRenderingMode(TextRenderingMode.ClearType);
            return new TextModes(visual.TextHintingMode, visual.TextRenderingMode);
        });

        await Assert.That(modes).IsEqualTo(new TextModes(TextHintingMode.Animated, TextRenderingMode.ClearType));
    }
}
