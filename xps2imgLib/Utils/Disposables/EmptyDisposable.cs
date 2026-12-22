using System;

namespace Xps2ImgLib.Utils.Disposables;

internal sealed class EmptyDisposable : IDisposable
{
    private EmptyDisposable()
    {
    }

    void IDisposable.Dispose()
    {
    }

    public static readonly EmptyDisposable Default = new EmptyDisposable();
}
