using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Windows.Forms;

using CommandLine.Utils;

using Xps2Img.Shared.TypeEditors;

using Xps2ImgUI.Controls.PropertyGridEx.ToolStripEx;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI.Controls.PropertyGridEx;

internal sealed partial class PropertyGridEx : PropertyGrid, IMessageFilter
{
    private const bool         UseAutoToolTip    = false;
    private const string       ExtendedCategory  = "Extended";
    private const int          LabelColumn       = 1;
    private const int          ValueColumn       = 2;
    private const long         PreviousKeyStateFlag = 1L << 30;
    private const ToolStripItemImageScaling ItemImageScaling = ToolStripItemImageScaling.SizeToFit;

    public PropertyGridEx()
    {
        var controls = Controls.OfType<Control>().ToArray();

        _toolStrip = (ToolStrip)controls.FirstOrDefault(c => c is ToolStrip)!;
        Debug.Assert(_toolStrip is not null);

        // Toolbar window is created after the grid one and resets image size if window DPI differs from the system one.
        _toolStrip.HandleCreated += delegate { ApplyImageSize(); };

        _docComment = controls.FirstOrDefault(c => c.GetType().Name == "HelpPane")!;
        Debug.Assert(_docComment is not null);

        // WinForms re-initializes the description pane when it is shown, which resets its line count.
        _docComment.HandleCreated += delegate { ScheduleDocLines(); };
        _docComment.VisibleChanged += delegate { ScheduleDocLines(); };

        _propertyGridView = controls.FirstOrDefault(c => c.GetType().Name == "PropertyGridView")!;
        Debug.Assert(_propertyGridView is not null);

        Editor = (TextBox)WinFormsAccessors.GetEditTextBox(_propertyGridView);

        // Check box rows show only the check box: the in-place text editor is kept hidden for them.
        Editor.VisibleChanged += delegate
        {
            if (Editor.Visible && IsCheckBoxGridItem(GetGridItemAt(new Point(Editor.Left, Editor.Top + Editor.Height / 2))))
            {
                Editor.Visible = false;
            }
        };

        // Add a custom service provider to give us control over the property value error dialog shown to the user.
        var serviceProvider = new PropertyGridExServiceProvider(this, _propertyGridView);
        WinFormsAccessors.SetServiceProvider(_propertyGridView, serviceProvider);
        _propertyGridView.Site = serviceProvider;

        ApplyDpi();
        InitGlyphs();
    }

    protected override void OnSystemColorsChanged(EventArgs e)
    {
        // https://stackoverflow.com/questions/7581892/toolstripbutton-disappear-from-propertygrid-when-user-log-in-to-windows
        UpdateGlyphImages();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        _backColorOriginal = BackColor;

        AddMessageFilter(true);
        ScheduleDocLines();

        BeginInvoke(new Action(SetMaxDropDownListHeight));
        BeginInvoke(new Action(MoveDropDownToGridDisplay));
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);

        ScheduleDocLines();
    }

    private void ScheduleDocLines()
    {
        if (IsHandleCreated)
        {
            BeginInvoke(new Action(ApplyDocLines));
        }
    }

    private void ApplyDocLines()
    {
        if (!(_pendingDocLines is int lines) || !_docComment.IsHandleCreated)
        {
            return;
        }

        // Without UserSized the grid layout resets the description pane to its optimal height.
        WinFormsAccessors.SetUserSized(_docComment, true);

        if (DocLines != lines)
        {
            WinFormsAccessors.SetLines(_docComment, lines);
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        AddMessageFilter(false);
        CleanupContextMenuStrip();

        base.OnHandleDestroyed(e);
    }

    protected override void OnSelectedObjectsChanged(EventArgs e)
    {
        SetSelectedObjectReadOnly();

        base.OnSelectedObjectsChanged(e);
    }

    protected override void OnSelectedGridItemChanged(SelectedGridItemChangedEventArgs e)
    {
        UpdateAutoComplete();

        base.OnSelectedGridItemChanged(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsSplitterFixed)
        {
            return;
        }

        base.OnMouseMove(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (IsSplitterFixed)
        {
            return;
        }

        base.OnMouseDown(e);
    }

    private void UpdateAutoComplete()
    {
        Editor.AutoCompleteMode   = AutoCompleteMode.None;
        Editor.AutoCompleteSource = AutoCompleteSource.None;

        if (!AllowAutoComplete || AutoCompleteSettings is null)
        {
            return;
        }

        // ReSharper disable once PossibleNullReferenceException
        var selectedPropName = SelectedGridItem!.HasPropertyDescriptor() ? SelectedGridItem!.PropertyDescriptor!.Name : string.Empty;

        var autoCompleteSettings = AutoCompleteSettings.FirstOrDefault(editAutoComplete => selectedPropName == editAutoComplete.PropName);
        if (autoCompleteSettings is null)
        {
            return;
        }

        Editor.AutoCompleteMode   = autoCompleteSettings.AutoCompleteMode;
        Editor.AutoCompleteSource = autoCompleteSettings.AutoCompleteSource;
    }

    public void RefreshLocalization()
    {
        var firstItemIndex = 0;

        RefreshGridButtons(CategorizedKey,  "Categorized");
        RefreshGridButtons(AlphabeticalKey, "Alphabetical");

        RefreshLocalization(_toolStrip.Items);
        Refresh();

        void RefreshGridButtons(string key, string defaultValue) =>
            (_toolStrip.Items.OfType<ToolStripButton>().FirstOrDefault(i => i.Text == defaultValue) ?? _toolStrip.Items[firstItemIndex++]).ToolTipText = GetLocalizedString(key, defaultValue);
    }

    private static void RefreshLocalization(IEnumerable items)
    {
        foreach (ToolStripItem item in items)
        {
            if (item is ILocalizableToolStripItem localizableToolStripItem)
            {
                localizableToolStripItem.RefreshLocalization();
            }

            if (item is ToolStripDropDownItem toolStripMenuItem)
            {
                RefreshLocalization(toolStripMenuItem.DropDownItems);
            }
        }
    }

    public void RemoveLastToolStripItem()
    {
        var lastIndex = _toolStrip.Items.Count - 1;
        if (lastIndex >= 0)
        {
            _toolStrip.Items.RemoveAt(lastIndex);
        }
    }

    public ToolStripSplitButton AddToolStripSplitButton(Func<string>? updateText, Func<string>? updateToolTipText, EventHandler eventHandler, params ToolStripButtonItem[] items)
    {
        var toolStripSplitButton = new ToolStripSplitButtonEx(updateText, updateToolTipText)
        {
            AutoToolTip = UseAutoToolTip,
            ImageScaling = ItemImageScaling
        };

        return AddToolStripSplitButton(toolStripSplitButton, eventHandler, items);
    }

    public ToolStripSplitButton AddToolStripSplitButton(string glyph, Func<string> updateToolTipText, EventHandler eventHandler, params ToolStripButtonItem[] items)
    {
        var toolStripSplitButton = AddToolStripSplitButton((Func<string>?)null, updateToolTipText, eventHandler, items);

        SetGlyph(toolStripSplitButton, glyph);

        return toolStripSplitButton;
    }

    private ToolStripSplitButton AddToolStripSplitButton(ToolStripSplitButton toolStripSplitButton, EventHandler eventHandler, params ToolStripButtonItem[] items)
    {
        // Unlike DropDownOpening, DropDownOpened is also raised for DropDown.Show().
        toolStripSplitButton.DropDownOpened += delegate { SuspendToolTips(toolStripSplitButton); };
        toolStripSplitButton.DropDownClosed += delegate { ResumeToolTips(toolStripSplitButton); };

        toolStripSplitButton.DropDown.KeepOpenOnCheck();

        _toolStrip.Items.Add(toolStripSplitButton);
        toolStripSplitButton.ButtonClick += eventHandler;

        foreach (var item in items)
        {
            if (item.IsSeparator)
            {
                toolStripSplitButton.DropDownItems.Add(new ToolStripSeparator());
                continue;
            }

            var itemControl = new ToolStripMenuItemEx(item.TextFunc) { AutoToolTip = UseAutoToolTip };
            itemControl.Click += item.EventHandler;

            toolStripSplitButton.DropDownItems.Add(itemControl);

            item.ToolStripItem = itemControl;
        }

        return toolStripSplitButton;
    }

    public ToolStripButton AddToolStripButton(Image image, Func<string> toolTipText, EventHandler eventHandler)
    {
        var toolStripButton = new ToolStripButtonEx(toolTipText)
        {
            Image = image,
            AutoToolTip = UseAutoToolTip,
            ImageScaling = ItemImageScaling
        };

        return AddToolStripButton(toolStripButton, eventHandler);
    }

    private ToolStripButton AddToolStripButton(ToolStripButton toolStripButton, EventHandler eventHandler)
    {
        toolStripButton.Click += eventHandler;
        _toolStrip.Items.Add(toolStripButton);
        return toolStripButton;
    }

    public void AddToolStripSeparator(bool alignRight = false) =>
        _toolStrip.Items.Add(new ToolStripSeparator { Alignment = alignRight ? ToolStripItemAlignment.Right : ToolStripItemAlignment.Left });

    private void MoveSplitterTo(int x) =>
        WinFormsAccessors.MoveSplitterTo(_propertyGridView, x);

    public void MoveSplitterByPercent(int percent) =>
        MoveSplitterTo(_propertyGridView.Width * percent / 100);

    private static readonly string[] MonospaceFontFamilies = { "Consolas", "Lucida Console", "Courier New" };
    
    public void SetDocMonospaceFont()
    {
        foreach (var newFont in MonospaceFontFamilies.Select(font => new Font(font, DocFont.Size, DocFont.Style, DocFont.Unit)))
        {
            if (newFont.Name != DocFont.Name)
            {
                DocFont = newFont;
                break;
            }
            newFont.Dispose();
        }
    }

    // ReSharper disable once UnusedMember.Global
    public void EnsurePendingChangesCommitted() =>
        WinFormsAccessors.EnsurePendingChangesCommitted(_propertyGridView);

    public new bool Validate()
    {
        HasErrors = false;
        WinFormsAccessors.EnsurePendingChangesCommitted(_propertyGridView);
        var isValid = !HasErrors;
        HasErrors = false;

        return isValid;
    }

    public void UpdateLayout() =>
        OnResize(EventArgs.Empty);

    public new void Focus() =>
        _propertyGridView.Focus();

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int PropertyViewHeight =>
        _propertyGridView.Height;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override bool Focused =>
        base.Focused || _propertyGridView.Focused || Editor.Focused;

    private int? _pendingDocLines;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int DocLines
    {
        // ReSharper disable once UnusedMember.Global
        get => WinFormsAccessors.GetLines(_docComment);
        set
        {
            _pendingDocLines = value;
            ApplyDocLines();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Font DocFont
    {
        get => _docComment.Font;
        set => _docComment.Font = value;
    }

    [Category(ExtendedCategory)]
    [DefaultValue(false)]
    public bool ReadOnly
    {
        get;
        set
        {
            field = value;
            SetSelectedObjectReadOnly();
        }
    }

    [Category(ExtendedCategory)]
    [DefaultValue(false)]
    public bool IsSplitterFixed { get; set; }

    [Category(ExtendedCategory)]
    [DefaultValue(false)]
    public bool ModernLook
    {
        get => DrawFlatToolbar;
        set
        {
            DrawFlatToolbar = value;
            BackColor = _backColorOriginal;
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToolStripRenderMode ContextMenuStripRenderMode =>
        ModernLook ? ToolStripRenderMode.ManagerRenderMode : ToolStripRenderMode.System;

    private void SetSelectedObjectReadOnly()
    {
        if (!HasSelectedObject)
        {
            return;
        }

        TypeDescriptor.AddAttributes(SelectedObject, new ReadOnlyAttribute(ReadOnly));

        Refresh();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override ContextMenuStrip? ContextMenuStrip
    {
        get => base.ContextMenuStrip;
        set => throw new InvalidOperationException("Internal use");
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextBox Editor { get; }

    // string label - property label
    // bool check   - check requested if true; otherwise reset should be executed
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, bool, bool>? ResetGroupCallback { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action? ResetAllAction { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<PropertyInfo, bool>? ResetByCategoryFilter { get; set; }

    public bool IsResetAllEnabled() =>
        IsResetByCategoryEnabled(null);

    public bool IsResetByCategoryEnabled(string? category)
    {
        var useCategory = !string.IsNullOrWhiteSpace(category);

        return !ReflectionUtils.ForEachPropertyInfo(SelectedObject!, ShouldResetProperty);

        bool ShouldResetProperty(PropertyInfo propertyInfo)
        {
            var categoryAttribute = propertyInfo.FirstOrDefaultAttribute<CategoryAttribute>();

            if (categoryAttribute is null || useCategory && category != categoryAttribute.Category || ResetByCategoryFilter is not null && !ResetByCategoryFilter(propertyInfo))
            {
                return true;
            }

            var defaultValue = propertyInfo.FirstOrNewAttribute(() => new DefaultValueAttribute(null)).Value;
            var propertyValue = propertyInfo.GetValue(SelectedObject, null);

            if (defaultValue is not null && propertyValue is not null && defaultValue.GetType() != propertyValue.GetType())
            {
                var typeConverter = ReflectionUtils.GetTypeConverter(propertyInfo);
                defaultValue = typeConverter.ConvertFrom(defaultValue);
            }

            return Equals(defaultValue, propertyValue);
        }
    }

    private void ResetAll()
    {
        if (ResetAllAction is not null)
        {
            ResetAllAction();
            return;
        }

        ResetByCategory(null);
    }

    public void ResetByCategory(string? category, bool isLabel = true)
    {
        var categoryName = category;

        var useCategory = !string.IsNullOrWhiteSpace(category);

        if (useCategory && isLabel)
        {
            var gridItem = this.FindGridItem(g => g.Label == category && g.IsCategory());
            if (gridItem is null)
            {
                return;
            }

            categoryName = this.GetCategoryName(gridItem);
        }

        ReflectionUtils.SetDefaultValues(SelectedObject!, ShouldResetProperty);

        Refresh();

        bool ShouldResetProperty(PropertyInfo propertyInfo) =>
            (!useCategory || categoryName == propertyInfo.FirstOrNewAttribute<CategoryAttribute>().Category) &&
            (ResetByCategoryFilter is null || ResetByCategoryFilter(propertyInfo));
    }

    private void SuspendToolTips(ToolStripItem openedItem)
    {
        _openedItem = openedItem;

        // ShowItemToolTips does not hide the tooltip which is already shown.
        UpdateToolTip(null);
        _toolStrip.ShowItemToolTips = false;
    }

    private void ResumeToolTips(ToolStripItem closedItem)
    {
        // Another menu might have been opened before this one is closed.
        if (_openedItem != closedItem)
        {
            return;
        }

        _openedItem = null;
        _toolStrip.ShowItemToolTips = true;
    }

    // Refresh must be false: otherwise the active item is kept and its tooltip is shown again.
    private void UpdateToolTip(ToolStripItem? item) =>
        WinFormsAccessors.UpdateToolTip(_toolStrip, item, false);

    public void UpdateToolStripToolTip()
    {
        ref var activeItem = ref WinFormsAccessors.CurrentlyActiveTooltipItem(_toolStrip);
        var oldItem = activeItem;

        activeItem = null;

        UpdateToolTip(oldItem);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new ToolStripRenderer? ToolStripRenderer => base.ToolStripRenderer;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [MemberNotNullWhen(true, nameof(SelectedObject))]
    public bool HasSelectedObject => SelectedObject is not null;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new object? SelectedObject
    {
        get => base.SelectedObject;
        set
        {
            HasErrors = false;
            base.SelectedObject = value;
        }
    }

    // ReSharper disable once UnusedMember.Global
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new object[] SelectedObjects
    {
        get => base.SelectedObjects;
        set
        {
            HasErrors = false;
            base.SelectedObjects = value;
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasErrors { get; internal set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool AllowAutoComplete
    {
        get;
        set
        {
            field = value;
            UpdateAutoComplete();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable<EditAutoComplete>? AutoCompleteSettings
    {
        get;
        set
        {
            field = value;
            UpdateAutoComplete();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [MaybeNull]
    public IEnumerable<string> UseF4OnDoubleClickForProperties
    {
        // ReSharper disable once UnusedMember.Global
        get => _useF4OnDoubleClickForProperties;
        set
        {
            if (_useF4OnDoubleClickForProperties is null)
            {
                _useF4OnDoubleClickForProperties = new HashSet<string>();
            }

            foreach (var propertyName in value)
            {
                _useF4OnDoubleClickForProperties.Add(propertyName);
            }

            AddMessageFilter(true);
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Win32Utils.Messages.WM_CONTEXTMENU)
        {
            base.ContextMenuStrip = CreateContextMenuStrip(m.LParam.GetPoint() == NegativePosition);
        }

        base.WndProc(ref m);
    }

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (ReadOnly && m.Msg == Win32Utils.Messages.WM_KEYDOWN && m.WParam.ToInt32() == Win32Utils.Keys.VK_DELETE && Focused)
        {
            return true;
        }

        if (m.Msg == Win32Utils.Messages.WM_KEYDOWN && HandleDropDownListKey(m.HWnd, m.WParam.ToInt32()))
        {
            return true;
        }

        if (_propertyGridView.Handle != m.HWnd)
        {
            return false;
        }

        var isLeftDown = m.Msg == Win32Utils.Messages.WM_LBUTTONDOWN;
        var isLeftDoubleClick = m.Msg == Win32Utils.Messages.WM_LBUTTONDBLCLK;

        if ((isLeftDown || isLeftDoubleClick) && HandleCheckBoxClick(m.LParam.GetPoint(), isLeftDoubleClick))
        {
            return true;
        }

        if (m.Msg == Win32Utils.Messages.WM_KEYDOWN && m.WParam.ToInt32() is Win32Utils.Keys.VK_SPACE or Win32Utils.Keys.VK_F4 && IsCheckBoxGridItem(SelectedGridItem))
        {
            if ((m.LParam.ToInt64() & PreviousKeyStateFlag) == 0)
            {
                ToggleCheckBox(SelectedGridItem);
            }

            return true;
        }

        if (IsSplitterFixed && m.Msg == Win32Utils.Messages.WM_LBUTTONDOWN && IsInsideSplitter(m.LParam.GetPoint()))
        {
            return false;
        }

        if (m.Msg == Win32Utils.Messages.WM_LBUTTONDBLCLK && IsSelectedGridItemUnderCursor(m.LParam.GetPoint()))
        {
            var propertyDescriptor = SelectedGridItem!.PropertyDescriptor;
            if (propertyDescriptor is not null && _useF4OnDoubleClickForProperties?.Contains(propertyDescriptor.Name) == true)
            {
                SendKeys.Send("{F4}");
                return true;
            }
        }

        return false;

        bool IsInsideSplitter(Point point) =>
            WinFormsAccessors.SplitterInside(_propertyGridView, point.X);
    }

    // WinForms commits the value on each Up/Down press in the opened list, and the grid refresh on value change closes it. Only the selection is moved here: it is committed when the list is closed, unless by Esc.
    private bool HandleDropDownListKey(IntPtr handle, int key)
    {
        if (key is not (Win32Utils.Keys.VK_UP or Win32Utils.Keys.VK_DOWN) ||
            FromHandle(handle) is not ListBox list ||
            list != WinFormsAccessors.GetDropDownListBox(_propertyGridView))
        {
            return false;
        }

        var index = list.SelectedIndex + (key == Win32Utils.Keys.VK_UP ? -1 : 1);
        if (index >= 0 && index < list.Items.Count)
        {
            list.SelectedIndex = index;
        }

        return true;
    }

    // Check box rows handle their own clicks: a press over the glyph toggles it, and a double-click on the label or elsewhere in the value cell toggles it.
    private bool HandleCheckBoxClick(Point point, bool doubleClick)
    {
        if (WinFormsAccessors.SplitterInside(_propertyGridView, point.X))
        {
            return false;
        }

        var position = WinFormsAccessors.FindPosition(_propertyGridView, point.X, point.Y);
        if (position == InvalidPosition)
        {
            return false;
        }

        var gridItem = GetGridItemAtRow(position.Y);
        if (!IsCheckBoxGridItem(gridItem))
        {
            return false;
        }

        if (position.X == LabelColumn)
        {
            if (!doubleClick)
            {
                return false;
            }

            SelectedGridItem = gridItem;
            ToggleCheckBox(gridItem);

            return true;
        }

        if (position.X != ValueColumn)
        {
            return false;
        }

        _propertyGridView.Focus();
        SelectedGridItem = gridItem;

        var cell = WinFormsAccessors.GetRectangle(_propertyGridView, position.Y, ValueColumn);
        var glyphWidth = WinFormsAccessors.GetValuePaintIndent(_propertyGridView);

        var insideGlyph = point.X >= cell.X && point.X < cell.X + glyphWidth;

        // The glyph toggles on press; the rest of the value cell toggles on double-click.
        if (doubleClick != insideGlyph)
        {
            ToggleCheckBox(gridItem);
        }

        return true;
    }

    private GridItem? GetGridItemAt(Point point)
    {
        var position = WinFormsAccessors.FindPosition(_propertyGridView, point.X, point.Y);
        return position == InvalidPosition ? null : GetGridItemAtRow(position.Y);
    }

    private GridItem? GetGridItemAtRow(int row) =>
        WinFormsAccessors.GetGridEntryFromRow(_propertyGridView, row) as GridItem;

    private static bool IsCheckBoxGridItem([NotNullWhen(true)] GridItem? gridItem)
    {
        var propertyDescriptor = gridItem?.PropertyDescriptor;

        return propertyDescriptor is not null &&
               propertyDescriptor.PropertyType == typeof(bool) &&
               propertyDescriptor.GetEditor(typeof(UITypeEditor)) is CheckBoxGlyphEditor;
    }

    private void ToggleCheckBox(GridItem gridItem)
    {
        if (!HasSelectedObject || ReadOnly || !IsCheckBoxGridItem(gridItem) || gridItem.PropertyDescriptor!.IsReadOnly)
        {
            return;
        }

        var propertyDescriptor = gridItem.PropertyDescriptor;
        var oldValue = propertyDescriptor.GetValue(SelectedObject);
        propertyDescriptor.SetValue(SelectedObject, !(bool)oldValue!);

        Refresh();

        OnPropertyValueChanged(new PropertyValueChangedEventArgs(gridItem, oldValue));
    }

    private void AddMessageFilter(bool add)
    {
        if (_isMessageFilterAdded && add)
        {
            return;
        }

        if (!_isMessageFilterAdded && !add)
        {
            return;
        }

        if (add)
        {
            Application.AddMessageFilter(this);
        }
        else
        {
            Application.RemoveMessageFilter(this);
        }

        _isMessageFilterAdded = add;
    }

    [Browsable(false)]
    public static ResourceManager? ResourceManager { get; set; }

    private readonly ToolStrip _toolStrip;
    private readonly Control _docComment;

    private readonly Control _propertyGridView;

    private ToolStripItem? _openedItem;

    private Color _backColorOriginal;

    private bool _isMessageFilterAdded;
    private HashSet<string>? _useF4OnDoubleClickForProperties;
}
