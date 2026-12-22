using System;
using System.Windows.Forms.Design;

namespace Xps2Img.Shared.TypeEditors;

internal static class Utils
{
    extension(IServiceProvider? provider)
    {
        public IWindowsFormsEditorService? GetWindowsFormsEditorService() =>
            (IWindowsFormsEditorService?) provider?.GetService(typeof (IWindowsFormsEditorService));
    }
}
