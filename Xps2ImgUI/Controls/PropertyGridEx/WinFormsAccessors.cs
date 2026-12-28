using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx;

// Signatures should match WinForms ones exactly, otherwise MissingMethodException or MissingFieldException is thrown on the first call.
internal static class WinFormsAccessors
{
    private const string AssemblySuffix       = ", System.Windows.Forms";
    private const string PropertyGridInternal = "System.Windows.Forms.PropertyGridInternal.";

    private const string PropertyGridView = PropertyGridInternal + "PropertyGridView" + AssemblySuffix;
    private const string DropDownHolder   = PropertyGridInternal + "PropertyGridView+DropDownHolder" + AssemblySuffix;
    private const string GridViewListBox  = PropertyGridInternal + "PropertyGridView+GridViewListBox" + AssemblySuffix;
    private const string GridViewTextBox  = PropertyGridInternal + "PropertyGridView+GridViewTextBox" + AssemblySuffix;
    private const string GridEntry        = PropertyGridInternal + "GridEntry" + AssemblySuffix;
    private const string GridErrorDialog  = PropertyGridInternal + "GridErrorDialog" + AssemblySuffix;
    private const string HelpPane         = PropertyGridInternal + "HelpPane" + AssemblySuffix;
    private const string SnappableControl = "System.Windows.Forms.PropertyGrid+SnappableControl" + AssemblySuffix;

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_DeviceDpiInternal")]
    public static extern void SetDeviceDpi(Control control, int deviceDpi);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_OriginalDeviceDpiInternal")]
    public static extern void SetOriginalDeviceDpi(Control control, int deviceDpi);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    public static extern void UpdateToolTip(ToolStrip toolStrip, ToolStripItem? item, bool refresh);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_currentlyActiveTooltipItem")]
    public static extern ref ToolStripItem? CurrentlyActiveTooltipItem(ToolStrip toolStrip);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    public static extern void RescaleConstants(PropertyGrid propertyGrid);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_toolStripButtonPaddingY")]
    public static extern ref int ToolStripButtonPaddingY(PropertyGrid propertyGrid);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Lines")]
    public static extern int GetLines([UnsafeAccessorType(HelpPane)] object helpPane);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Lines")]
    public static extern void SetLines([UnsafeAccessorType(HelpPane)] object helpPane, int lines);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_UserSized")]
    public static extern void SetUserSized([UnsafeAccessorType(SnappableControl)] object helpPane, bool userSized);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_EditTextBox")]
    [return: UnsafeAccessorType(GridViewTextBox)]
    public static extern object GetEditTextBox([UnsafeAccessorType(PropertyGridView)] object propertyGridView);

    // Creates the list if there is none.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_DropDownListBox")]
    [return: UnsafeAccessorType(GridViewListBox)]
    public static extern object GetDropDownListBox([UnsafeAccessorType(PropertyGridView)] object propertyGridView);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_ServiceProvider")]
    public static extern void SetServiceProvider([UnsafeAccessorType(PropertyGridView)] object propertyGridView, IServiceProvider? serviceProvider);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_ValuePaintIndent")]
    public static extern int GetValuePaintIndent([UnsafeAccessorType(PropertyGridView)] object propertyGridView);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_RowHeight")]
    public static extern int GetRowHeight([UnsafeAccessorType(PropertyGridView)] object propertyGridView);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    public static extern bool EnsurePendingChangesCommitted([UnsafeAccessorType(PropertyGridView)] object propertyGridView);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    public static extern Point FindPosition([UnsafeAccessorType(PropertyGridView)] object propertyGridView, int x, int y);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    [return: UnsafeAccessorType(GridEntry)]
    public static extern object? GetGridEntryFromRow([UnsafeAccessorType(PropertyGridView)] object propertyGridView, int row);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    public static extern Rectangle GetRectangle([UnsafeAccessorType(PropertyGridView)] object propertyGridView, int row, int column);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    public static extern bool SplitterInside([UnsafeAccessorType(PropertyGridView)] object propertyGridView, int x);

    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    public static extern void MoveSplitterTo([UnsafeAccessorType(PropertyGridView)] object propertyGridView, int x);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType(DropDownHolder)]
    public static extern object CreateDropDownHolder([UnsafeAccessorType(PropertyGridView)] object propertyGridView);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_detailsTextBox")]
    public static extern ref TextBox DetailsTextBox([UnsafeAccessorType(GridErrorDialog)] object gridErrorDialog);
}
