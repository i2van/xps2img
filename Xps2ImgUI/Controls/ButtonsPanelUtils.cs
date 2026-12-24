using System.Drawing;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls;

internal static class ButtonsPanelUtils
{
    // Themed button has transparent edge of one physical pixel regardless of DPI.
    // It is moved out of the panel to align button border with the controls above. Negative margins are not supported by WinForms.
    public static Rectangle ExtendByButtonEdge(Rectangle displayRectangle)
    {
        if (Application.RenderWithVisualStyles)
        {
            displayRectangle.Width++;
        }

        return displayRectangle;
    }
}
