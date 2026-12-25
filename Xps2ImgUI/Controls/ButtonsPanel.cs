using System.Drawing;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls;

internal sealed class ButtonsPanel : Panel
{
    public override Rectangle DisplayRectangle =>
        ButtonsPanelUtils.ExtendByButtonEdge(base.DisplayRectangle);
}
