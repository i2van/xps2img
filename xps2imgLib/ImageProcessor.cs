using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;

using Xps2ImgLib.Utils;
using Xps2ImgLib.Utils.Disposables;

namespace Xps2ImgLib
{
    public static partial class ImageProcessor
    {
        public static T ProcessData<T, TParam>(this BitmapSource bitmapFrame, Func<Parameters<TParam>, T> processData, TParam parameter)
        {
            var handle = bitmapFrame.GetHandle();

            var lockHandle = IntPtr.Zero;

            // ReSharper disable once AccessToModifiedClosure
            using (new DisposableAction(() => lockHandle.ToSafeHandle().Dispose()))
            {
                var int32Rect = new Int32Rect(0, 0, bitmapFrame.PixelWidth, bitmapFrame.PixelHeight);

                Lock(handle, ref int32Rect, LockFlags.MIL_LOCK_READ, out lockHandle).CheckHResult();

                GetDataPointer(lockHandle, out _, out var data).CheckHResult();
                GetStride(lockHandle, out var stride).CheckHResult();

                return processData(Parameters.Create(data, stride, int32Rect.Width, int32Rect.Height, parameter));
            }
        }

        // ReSharper disable InconsistentNaming
        private enum LockFlags
        {
            MIL_LOCK_READ = 1
        }
        // ReSharper restore InconsistentNaming

        [DllImport("WindowsCodecs.dll", EntryPoint = "IWICBitmap_Lock_Proxy")]
        private static extern int Lock(IntPtr thisPtr, ref Int32Rect prcLock, LockFlags flags, out IntPtr ppILock);

        [LibraryImport("WindowsCodecs.dll", EntryPoint = "IWICBitmapLock_GetDataPointer_STA_Proxy")]
        private static partial int GetDataPointer(IntPtr pILock, out uint pcbBufferSize, out IntPtr ppbData);

        [LibraryImport("WindowsCodecs.dll", EntryPoint = "IWICBitmapLock_GetStride_Proxy")]
        private static partial int GetStride(IntPtr pILock, out uint pcbStride);
    }
}