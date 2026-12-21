using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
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

namespace Xps2ImgUI.Controls.PropertyGridEx
{
    public partial class PropertyGridEx : PropertyGrid, IMessageFilter
    {
        private const bool         UseAutoToolTip    = false;
        private const string       ExtendedCategory  = "Extended";
        private const int          LabelColumn       = 1;
        private const int          ValueColumn       = 2;
        private const long         PreviousKeyStateFlag = 1L << 30;
        private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
        private const ToolStripItemImageScaling ItemImageScaling = ToolStripItemImageScaling.SizeToFit;

        public PropertyGridEx()
        {
            var controls = Controls.OfType<Control>().ToArray();

            _toolStrip = (ToolStrip)controls.FirstOrDefault(c => c is ToolStrip);
            Debug.Assert(_toolStrip != null);

            _updateToolTipMethodInfo = typeof(ToolStrip).GetMethod("UpdateToolTip", InstanceNonPublic);
            Debug.Assert(_updateToolTipMethodInfo != null);

            _docComment = controls.FirstOrDefault(c => c.GetType().Name == "HelpPane");
            Debug.Assert(_docComment != null);

            // WinForms re-initializes the description pane when it is shown, which resets its line count.
            _docComment.HandleCreated += delegate { ScheduleDocLines(); };
            _docComment.VisibleChanged += delegate { ScheduleDocLines(); };

            // ReSharper disable once PossibleNullReferenceException
            var docCommentType = _docComment.GetType();

            _docLinesPropertyInfo = docCommentType.GetProperty("Lines");
            _docFontPropertyInfo  = docCommentType.GetProperty("Font");

            // Without UserSized the grid layout resets the description pane to its optimal height.
            _docUserSizedPropertyInfo = docCommentType.GetProperty("UserSized", InstanceNonPublic);
            Debug.Assert(_docUserSizedPropertyInfo != null);

            _propertyGridView = controls.FirstOrDefault(c => c.GetType().Name == "PropertyGridView");
            Debug.Assert(_propertyGridView != null);

            // ReSharper disable once PossibleNullReferenceException
            var propertyGridViewType = _propertyGridView.GetType();

            Editor = (TextBox)propertyGridViewType.GetProperty("EditTextBox", InstanceNonPublic)?.GetValue(_propertyGridView, null);
            Debug.Assert(Editor != null);

            // Check box rows show only the check box: the in-place text editor is kept hidden for them.
            Editor.VisibleChanged += delegate
            {
                if (Editor.Visible && IsCheckBoxGridItem(GetGridItemAt(new Point(Editor.Left, Editor.Top + Editor.Height / 2))))
                {
                    Editor.Visible = false;
                }
            };

            _propertyGridViewGetRectangleMethodInfo = propertyGridViewType.GetMethod("GetRectangle", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(int), typeof(int) }, null);
            Debug.Assert(_propertyGridViewGetRectangleMethodInfo != null);

            _propertyGridViewValuePaintIndentPropertyInfo = propertyGridViewType.GetProperty("ValuePaintIndent", BindingFlags.Instance | BindingFlags.Public);
            Debug.Assert(_propertyGridViewValuePaintIndentPropertyInfo != null);

            _propertyGridViewEnsurePendingChangesCommittedMethodInfo = propertyGridViewType.GetMethod("EnsurePendingChangesCommitted", InstanceNonPublic | BindingFlags.Public);
            Debug.Assert(_propertyGridViewEnsurePendingChangesCommittedMethodInfo != null);

            _propertyGridViewFindPositionMethodInfo = propertyGridViewType.GetMethod("FindPosition", InstanceNonPublic);
            Debug.Assert(_propertyGridViewFindPositionMethodInfo != null);

            _propertyGridViewGetGridEntryFromRowMethodInfo = propertyGridViewType.GetMethod("GetGridEntryFromRow", InstanceNonPublic);
            Debug.Assert(_propertyGridViewGetGridEntryFromRowMethodInfo != null);

            _propertyGridViewSplitterInsideMethodInfo = propertyGridViewType.GetMethod("SplitterInside", InstanceNonPublic);
            Debug.Assert(_propertyGridViewSplitterInsideMethodInfo != null);

            // Add a custom service provider to give us control over the property value error dialog shown to the user.
            propertyGridViewType.GetProperty("ServiceProvider", InstanceNonPublic | BindingFlags.Public)?.SetValue(_propertyGridView, new PropertyGridExServiceProvider(this));
        }

        protected override void OnSystemColorsChanged(EventArgs e)
        {
            // https://stackoverflow.com/questions/7581892/toolstripbutton-disappear-from-propertygrid-when-user-log-in-to-windows
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            _backColorOriginal = BackColor;

            AddMessageFilter(true);
            ScheduleDocLines();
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

            _docUserSizedPropertyInfo?.SetValue(_docComment, true);

            if (DocLines != lines)
            {
                _docLinesPropertyInfo.SetValue(_docComment, lines, null);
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

            if (!AllowAutoComplete || AutoCompleteSettings == null)
            {
                return;
            }

            // ReSharper disable once PossibleNullReferenceException
            var selectedPropName = SelectedGridItem.HasPropertyDescriptor() ? SelectedGridItem.PropertyDescriptor.Name : string.Empty;

            var autoCompleteSettings = AutoCompleteSettings.FirstOrDefault(editAutoComplete => selectedPropName == editAutoComplete.PropName);
            if (autoCompleteSettings == null)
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

        public ToolStripSplitButton AddToolStripSplitButton(Func<string> updateText, Func<string> updateToolTipText, Func<Image> updateImage, EventHandler eventHandler, params ToolStripButtonItem[] items) =>
            AddToolStripSplitButton(updateImage?.Invoke(), updateText, updateToolTipText, updateImage, eventHandler, items);

        public ToolStripSplitButton AddToolStripSplitButton(Image image, Func<string> updateText, Func<string> updateToolTipText, Func<Image> updateImage, EventHandler eventHandler, params ToolStripButtonItem[] items)
        {
            var toolStripSplitButton = new ToolStripSplitButtonEx(updateText, updateToolTipText, updateImage)
            {
                Image = image,
                AutoToolTip = UseAutoToolTip,
                ImageScaling = ItemImageScaling
            };

            return AddToolStripSplitButton(toolStripSplitButton, eventHandler, items);
        }

        public ToolStripSplitButton AddToolStripSplitButton(Image image, Func<string> updateToolTipText, EventHandler eventHandler, params ToolStripButtonItem[] items) =>
            AddToolStripSplitButton(image, null, updateToolTipText, null, eventHandler, items);

        public ToolStripSplitButton AddToolStripSplitButton(Func<string> updateToolTipText, Func<Image> updateImage, EventHandler eventHandler, params ToolStripButtonItem[] items) =>
            AddToolStripSplitButton(updateImage(), null, updateToolTipText, updateImage, eventHandler, items);

        public ToolStripSplitButton AddToolStripSplitButton(ToolStripSplitButton toolStripSplitButton, EventHandler eventHandler, params ToolStripButtonItem[] items)
        {
            toolStripSplitButton.DropDownOpening += (sender, eventArgs) => UpdateToolTip(null);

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
            _propertyGridView
                .GetType()
                .GetMethod("MoveSplitterTo", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.Invoke(_propertyGridView, new object[] { x });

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
            _propertyGridViewEnsurePendingChangesCommittedMethodInfo.Invoke(_propertyGridView, new object[0]);

        public new bool Validate()
        {
            HasErrors = false;
            _propertyGridViewEnsurePendingChangesCommittedMethodInfo.Invoke(_propertyGridView, new object[0]);
            var isValid = !HasErrors;
            HasErrors = false;

            return isValid;
        }

        private readonly PropertyInfo _docLinesPropertyInfo;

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
        private readonly PropertyInfo _docUserSizedPropertyInfo;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int DocLines
        {
            // ReSharper disable once UnusedMember.Global
            get => (int)_docLinesPropertyInfo.GetValue(_docComment, null);
            set
            {
                _pendingDocLines = value;
                ApplyDocLines();
            }
        }

        private readonly PropertyInfo _docFontPropertyInfo;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font DocFont
        {
            get => (Font)_docFontPropertyInfo.GetValue(_docComment, null);
            set => _docFontPropertyInfo.SetValue(_docComment, value, null);
        }

        private bool _readOnly;
        
        [Category(ExtendedCategory)]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get => _readOnly;
            set
            {
                _readOnly = value;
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

            TypeDescriptor.AddAttributes(SelectedObject, new ReadOnlyAttribute(_readOnly));

            Refresh();
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override ContextMenuStrip ContextMenuStrip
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
        public Func<string, bool, bool> ResetGroupCallback { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Action ResetAllAction { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<PropertyInfo, bool> ResetByCategoryFilter { get; set; }

        public bool IsResetAllEnabled() =>
            IsResetByCategoryEnabled(null);

        public bool IsResetByCategoryEnabled(string category)
        {
            var useCategory = !string.IsNullOrEmpty(category);

            return !ReflectionUtils.ForEachPropertyInfo(SelectedObject, ShouldResetProperty);

            bool ShouldResetProperty(PropertyInfo propertyInfo)
            {
                var categoryAttribute = propertyInfo.FirstOrDefaultAttribute<CategoryAttribute>();

                if (categoryAttribute == null || useCategory && category != categoryAttribute.Category || ResetByCategoryFilter != null && !ResetByCategoryFilter(propertyInfo))
                {
                    return true;
                }

                var defaultValue = propertyInfo.FirstOrNewAttribute(() => new DefaultValueAttribute(null)).Value;
                var propertyValue = propertyInfo.GetValue(SelectedObject, null);

                if (defaultValue != null && propertyValue != null && defaultValue.GetType() != propertyValue.GetType())
                {
                    var typeConverter = ReflectionUtils.GetTypeConverter(propertyInfo);
                    defaultValue = typeConverter.ConvertFrom(defaultValue);
                }

                return Equals(defaultValue, propertyValue);
            }
        }

        public void ResetAll()
        {
            if (ResetAllAction != null)
            {
                ResetAllAction();
                return;
            }

            ResetByCategory(null);
        }

        public void ResetByCategory(string category, bool isLabel = true)
        {
            var categoryName = category;

            var useCategory = !string.IsNullOrEmpty(category);

            if (useCategory && isLabel)
            {
                var gridItem = this.FindGridItem(g => g.Label == category && g.IsCategory());
                if (gridItem == null)
                {
                    return;
                }

                categoryName = this.GetCategoryName(gridItem);
            }

            ReflectionUtils.SetDefaultValues(SelectedObject, ShouldResetProperty);

            Refresh();

            bool ShouldResetProperty(PropertyInfo propertyInfo) =>
                (!useCategory || categoryName == propertyInfo.FirstOrNewAttribute<CategoryAttribute>().Category) &&
                (ResetByCategoryFilter == null || ResetByCategoryFilter(propertyInfo));
        }

        private void UpdateToolTip(object obj) =>
            _updateToolTipMethodInfo.Invoke(_toolStrip, new object[] { obj, true });

        public void UpdateToolStripToolTip()
        {
            var oldValue = CurrentlyActiveTooltipItem.GetValue(_toolStrip);

            CurrentlyActiveTooltipItem.SetValue(_toolStrip, null);

            UpdateToolTip(oldValue);
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new ToolStripRenderer ToolStripRenderer => base.ToolStripRenderer;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool HasSelectedObject => SelectedObject != null;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new object SelectedObject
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

        private bool _allowAutoComplete;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool AllowAutoComplete
        {
            get => _allowAutoComplete;
            set
            {
                _allowAutoComplete = value;
                UpdateAutoComplete();
            }
        }

        private IEnumerable<EditAutoComplete> _autoCompleteSettings;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IEnumerable<EditAutoComplete> AutoCompleteSettings
        {
            get => _autoCompleteSettings;
            set
            {
                _autoCompleteSettings = value;
                UpdateAutoComplete();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IEnumerable<string> UseF4OnDoubleClickForProperties
        {
            // ReSharper disable once UnusedMember.Global
            get => _useF4OnDoubleClickForProperties;
            set
            {
                if (_useF4OnDoubleClickForProperties == null)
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
            if (_readOnly && m.Msg == Win32Utils.Messages.WM_KEYDOWN && m.WParam.ToInt32() == Win32Utils.Keys.VK_DELETE && Focused)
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

            if (m.Msg == Win32Utils.Messages.WM_KEYDOWN && m.WParam.ToInt32() == Win32Utils.Keys.VK_SPACE && IsCheckBoxGridItem(SelectedGridItem))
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
                var propertyDescriptor = SelectedGridItem.PropertyDescriptor;
                if (propertyDescriptor != null && _useF4OnDoubleClickForProperties?.Contains(propertyDescriptor.Name) == true)
                {
                    SendKeys.Send("{F4}");
                    return true;
                }
            }

            return false;

            bool IsInsideSplitter(Point point) =>
                (bool)_propertyGridViewSplitterInsideMethodInfo.Invoke(_propertyGridView, new object[] { point.X });
        }

        // Check box rows handle their own clicks: a press over the glyph toggles it, and a double-click on the label or elsewhere in the value cell toggles it.
        private bool HandleCheckBoxClick(Point point, bool doubleClick)
        {
            if ((bool)_propertyGridViewSplitterInsideMethodInfo.Invoke(_propertyGridView, new object[] { point.X }))
            {
                return false;
            }

            var position = (Point)_propertyGridViewFindPositionMethodInfo.Invoke(_propertyGridView, new object[] { point.X, point.Y });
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

            var cell = (Rectangle)_propertyGridViewGetRectangleMethodInfo.Invoke(_propertyGridView, new object[] { position.Y, ValueColumn });
            var glyphWidth = (int)_propertyGridViewValuePaintIndentPropertyInfo.GetValue(_propertyGridView);

            var insideGlyph = point.X >= cell.X && point.X < cell.X + glyphWidth;

            // The glyph toggles on press; the rest of the value cell toggles on double-click.
            if (doubleClick != insideGlyph)
            {
                ToggleCheckBox(gridItem);
            }

            return true;
        }

        private GridItem GetGridItemAt(Point point)
        {
            var position = (Point)_propertyGridViewFindPositionMethodInfo.Invoke(_propertyGridView, new object[] { point.X, point.Y });
            return position == InvalidPosition ? null : GetGridItemAtRow(position.Y);
        }

        private GridItem GetGridItemAtRow(int row) =>
            _propertyGridViewGetGridEntryFromRowMethodInfo.Invoke(_propertyGridView, new object[] { row }) as GridItem;

        private static bool IsCheckBoxGridItem(GridItem gridItem)
        {
            var propertyDescriptor = gridItem?.PropertyDescriptor;

            return propertyDescriptor != null &&
                   propertyDescriptor.PropertyType == typeof(bool) &&
                   propertyDescriptor.GetEditor(typeof(UITypeEditor)) is CheckBoxGlyphEditor;
        }

        private void ToggleCheckBox(GridItem gridItem)
        {
            if (!HasSelectedObject || ReadOnly || !IsCheckBoxGridItem(gridItem) || gridItem.PropertyDescriptor.IsReadOnly)
            {
                return;
            }

            var propertyDescriptor = gridItem.PropertyDescriptor;
            var oldValue = propertyDescriptor.GetValue(SelectedObject);
            propertyDescriptor.SetValue(SelectedObject, !(bool)oldValue);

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
        public static ResourceManager ResourceManager { get; set; }

        private readonly ToolStrip _toolStrip;
        private readonly Control _docComment;

        private readonly Control _propertyGridView;

        private readonly MethodInfo _propertyGridViewEnsurePendingChangesCommittedMethodInfo;
        private readonly MethodInfo _propertyGridViewFindPositionMethodInfo;
        private readonly MethodInfo _propertyGridViewGetGridEntryFromRowMethodInfo;
        private readonly MethodInfo _propertyGridViewSplitterInsideMethodInfo;
        private readonly MethodInfo _propertyGridViewGetRectangleMethodInfo;
        private readonly PropertyInfo _propertyGridViewValuePaintIndentPropertyInfo;

        private readonly MethodInfo _updateToolTipMethodInfo;

        private Color _backColorOriginal;

        private bool _isMessageFilterAdded;
        private HashSet<string> _useF4OnDoubleClickForProperties;

        private FieldInfo CurrentlyActiveTooltipItem =>
            typeof(ToolStrip).GetField("_currentlyActiveTooltipItem", InstanceNonPublic);
    }
}
