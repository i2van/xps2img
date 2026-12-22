using System;

namespace Xps2ImgUI.Controls.Data;

internal readonly record struct ResetCategory(string Name, Func<string> Label);
