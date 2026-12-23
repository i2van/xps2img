using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Xps2ImgTests;

internal static class StaThread
{
    public static T Run<T>(Func<T> func)
    {
        T result = default!;
        ExceptionDispatchInfo? exception = null;

        var thread = new Thread(() =>
        {
            try
            {
                result = func();
            }
            catch (Exception ex)
            {
                exception = ExceptionDispatchInfo.Capture(ex);
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        exception?.Throw();

        return result;
    }
}
