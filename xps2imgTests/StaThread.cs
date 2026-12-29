using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;

namespace Xps2ImgTests;

internal static class StaThread
{
    public static T Run<T>(Func<T> func)
    {
        T result = default!;
        ExceptionDispatchInfo? exception = null;

        var thread = new Thread(() =>
        {
            // Otherwise WinForms shows the error dialog for exceptions in window messages, so the test never ends.
            Application.ThreadException += (_, e) => SetException(e.Exception);

            try
            {
                result = func();
            }
            catch (Exception ex)
            {
                SetException(ex);
            }

            void SetException(Exception ex) =>
                exception ??= ExceptionDispatchInfo.Capture(ex);
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        exception?.Throw();

        return result;
    }
}
