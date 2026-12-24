using System.Drawing;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls;

internal sealed class ButtonsFlowLayoutPanel : FlowLayoutPanel
{
    public override Rectangle DisplayRectangle =>
        ButtonsPanelUtils.ExtendByButtonEdge(base.DisplayRectangle);
}
