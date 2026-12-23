using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

using Xps2ImgLib.Utils.Disposables;

namespace Xps2ImgLib.Utils;

// Accessor signatures should match PresentationCore ones exactly, otherwise MissingMethodException is thrown on the first call.
internal static class PresentationCoreUtils
{
    private const string AssemblySuffix = ", PresentationCore";

    private const string BitmapSourceSafeMILHandle = "System.Windows.Media.Imaging.BitmapSourceSafeMILHandle" + AssemblySuffix;
    private const string ContextLayoutManager      = "System.Windows.ContextLayoutManager" + AssemblySuffix;
    private const string SafeMILHandle             = "System.Windows.Media.SafeMILHandle" + AssemblySuffix;

    // UnsafeAccessor does not support non-public value types.
    private static readonly MethodInfo? CheckMethodInfo = typeof(BitmapSource).Assembly.GetType("MS.Internal.HRESULT")?.GetMethod("Check");

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_WicSourceHandle")]
    [return: UnsafeAccessorType(BitmapSourceSafeMILHandle)]
    private static extern object GetWicSourceHandle(BitmapSource bitmapSource);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType(SafeMILHandle)]
    private static extern object CreateSafeMILHandle(IntPtr handle);

    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "From")]
    [return: UnsafeAccessorType(ContextLayoutManager)]
    private static extern object GetContextLayoutManager([UnsafeAccessorType(ContextLayoutManager)] object? type, Dispatcher dispatcher);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "UpdateLayout")]
    private static extern void UpdateContextLayout([UnsafeAccessorType(ContextLayoutManager)] object contextLayoutManager);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_VisualTextHintingMode")]
    public static extern void SetTextHintingMode(this Visual visual, TextHintingMode textHintingMode);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_VisualTextRenderingMode")]
    public static extern void SetTextRenderingMode(this Visual visual, TextRenderingMode textRenderingMode);

    extension(Dispatcher dispatcher)
    {
        public void UpdateLayout() =>
            UpdateContextLayout(GetContextLayoutManager(null, dispatcher));
    }

    extension(int code)
    {
        public void CheckHResult()
        {
            if (code >= 0)
            {
                return;
            }

            CheckMethodInfo?.Invoke(null, [code]);

            Marshal.ThrowExceptionForHR(code);
        }
    }

    extension(BitmapSource bitmapSource)
    {
        public IntPtr GetHandle() =>
            ((SafeHandle)GetWicSourceHandle(bitmapSource)).DangerousGetHandle();
    }

    extension(IntPtr handle)
    {
        public IDisposable ToSafeHandle() =>
            handle == IntPtr.Zero
                ? EmptyDisposable.Default
                : (IDisposable)CreateSafeMILHandle(handle);
    }
}
