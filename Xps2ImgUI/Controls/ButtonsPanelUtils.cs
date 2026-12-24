using System.Drawing;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls;

internal static class ButtonsPanelUtils
{
    // Themed button has transparent edge of one physical pixel regardless of DPI.
    // It is moved out of the panel to align button border with the controls above. Negative margins are not supported by WinForms.
    // Dark button has no such edge, so its border would be trimmed.
    public static Rectangle ExtendByButtonEdge(Rectangle displayRectangle)
    {
        const int themedButtonEdge = 1;

        if (Application.RenderWithVisualStyles && !Application.IsDarkModeEnabled)
        {
            displayRectangle.Width += themedButtonEdge;
        }

        return displayRectangle;
    }
}
