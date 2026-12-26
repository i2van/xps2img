using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx;

internal partial class PropertyGridEx
{
    private static readonly Size LogicalImageSize = new(16, 16);

    // Fits the longest list of the options, which is the image pixel format one, with its borders.
    private const int MaxDropDownListRows = 13;

    // UnsafeAccessor does not support fields of non-public types.
    private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

    // Called on handle creation as well, before the first layout.
    protected override void RescaleConstantsForDpi(int deviceDpiOld, int deviceDpiNew)
    {
        base.RescaleConstantsForDpi(deviceDpiOld, deviceDpiNew);
        ApplyDpi();
    }

    protected override void OnDpiChangedBeforeParent(EventArgs e)
    {
        ApplyDpi();
        base.OnDpiChangedBeforeParent(e);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);

        // Form and its children are not resized yet.
        if (IsHandleCreated)
        {
            BeginInvoke(new Action(RestoreLayout));
        }

        void RestoreLayout()
        {
            ApplyDocLines();
            UpdateLayout();
            SetMaxDropDownListHeight();
            MoveDropDownToGridDisplay();
        }
    }

    // WinForms limits the list to 200 logical pixels and restores the limit on each DPI change.
    private void SetMaxDropDownListHeight()
    {
        var maxHeightFieldInfo = _propertyGridView.GetType().GetField("_maxListBoxHeight", InstanceNonPublic);
        Debug.Assert(maxHeightFieldInfo is not null);

        // The list row might be higher than the grid one by 2 pixels.
        maxHeightFieldInfo?.SetValue(_propertyGridView, MaxDropDownListRows * (WinFormsAccessors.GetRowHeight(_propertyGridView) + 2));
    }

    // Drop-down window is reused and gets the grid font, which is already scaled. If window DPI differs from the grid one its content scales the font again.
    private void MoveDropDownToGridDisplay()
    {
        var dropDownFieldInfo = _propertyGridView.GetType().GetField("_dropDownHolder", InstanceNonPublic);
        Debug.Assert(dropDownFieldInfo is not null);

        if (dropDownFieldInfo is null || !_propertyGridView.IsHandleCreated)
        {
            return;
        }

        if (dropDownFieldInfo.GetValue(_propertyGridView) is not Form dropDown)
        {
            dropDown = (Form)WinFormsAccessors.CreateDropDownHolder(_propertyGridView);
            dropDownFieldInfo.SetValue(_propertyGridView, dropDown);
        }

        if (dropDown.Visible)
        {
            return;
        }

        // DPI is changed only for the created window.
        _ = dropDown.Handle;
        dropDown.Location = _propertyGridView.PointToScreen(Point.Empty);

        // WinForms is not notified about DPI change of the hidden drop-down.
        WinFormsAccessors.SetDeviceDpi(dropDown, DeviceDpi);

        ResetDropDownList();
    }

    // List is reused and keeps the font scaled for the previous display. It is created again on demand.
    private void ResetDropDownList()
    {
        var listFieldInfo = _propertyGridView.GetType().GetField("_listBox", InstanceNonPublic);
        Debug.Assert(listFieldInfo is not null);

        if (listFieldInfo?.GetValue(_propertyGridView) is not ListBox list)
        {
            return;
        }

        listFieldInfo.SetValue(_propertyGridView, null);
        list.Dispose();
    }

    // While original DPI differs from the current one WinForms recreates toolbar on each layout, so all custom buttons are lost.
    private void ApplyDpi()
    {
        WinFormsAccessors.RescaleConstants(this);
        WinFormsAccessors.SetOriginalDeviceDpi(this, DeviceDpi);

        _toolStrip.ImageScalingSize = LogicalToDeviceUnits(LogicalImageSize);
        UpdateGlyphImages();
    }
}
