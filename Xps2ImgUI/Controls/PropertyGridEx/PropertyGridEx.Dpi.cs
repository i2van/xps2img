using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx;

internal partial class PropertyGridEx
{
    private static readonly Size LogicalImageSize = new(16, 16);

    private static readonly MethodInfo? RescaleConstantsMethodInfo = typeof(PropertyGrid).GetMethod("RescaleConstants", InstanceNonPublic, Type.EmptyTypes);
    private static readonly PropertyInfo? DeviceDpiPropertyInfo = typeof(Control).GetProperty("DeviceDpiInternal", InstanceNonPublic);
    private static readonly PropertyInfo? OriginalDeviceDpiPropertyInfo = typeof(Control).GetProperty("OriginalDeviceDpiInternal", InstanceNonPublic);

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
            MoveDropDownToGridDisplay();
        }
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
            dropDown = (Form)Activator.CreateInstance(dropDownFieldInfo.FieldType, InstanceNonPublic, null, [_propertyGridView], null)!;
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
        Debug.Assert(DeviceDpiPropertyInfo is not null);
        DeviceDpiPropertyInfo?.SetValue(dropDown, DeviceDpi);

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
        Debug.Assert(RescaleConstantsMethodInfo is not null);
        Debug.Assert(OriginalDeviceDpiPropertyInfo is not null);

        RescaleConstantsMethodInfo?.Invoke(this, null);
        OriginalDeviceDpiPropertyInfo?.SetValue(this, DeviceDpi);

        _toolStrip.ImageScalingSize = LogicalToDeviceUnits(LogicalImageSize);
        UpdateGlyphImages();
    }
}
