using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Forms.Design;

using System.Threading.Tasks;

using Xps2Img.Shared.TypeEditors;

using Xps2ImgLib;

using Xps2ImgUI.Controls.PropertyGridEx;

namespace Xps2ImgTests;

// Fails if WinForms internals used by the property grid are changed.
[NotInParallel(nameof(WinFormsAccessorsTests))]
public sealed class WinFormsAccessorsTests
{
    private const int ValueColumn = 2;

    public sealed class Sample
    {
        [DefaultValue("default")]
        public string Text { get; set; } = "value";

        public DayOfWeek Day { get; set; }

        public ImagePixelFormat PixelFormat { get; set; }

        [Editor(typeof(CheckBoxGlyphEditor), typeof(UITypeEditor))]
        public bool Check { get; set; }
    }

    private sealed class GridForm : Form
    {
        public PropertyGridEx Grid { get; } = new PropertyGridEx { Dock = DockStyle.Fill };

        public ToolStrip ToolStrip => Grid.Controls.OfType<ToolStrip>().First();
        public Control HelpPane    => FindControl("HelpPane");
        public Control View        => FindControl("PropertyGridView");

        public GridForm()
        {
            StartPosition = FormStartPosition.Manual;
            Location      = new Point(-10000, -10000);
            Size          = new Size(400, 400);
            ShowInTaskbar = false;
            Controls.Add(Grid);
        }

        protected override bool ShowWithoutActivation => true;

        public int GetRow(string label) =>
            Enumerable.Range(0, 10).First(row => WinFormsAccessors.GetGridEntryFromRow(View, row) is GridItem gridItem && gridItem.Label == label);

        private Control FindControl(string typeName) =>
            Grid.Controls.OfType<Control>().First(c => c.GetType().Name == typeName);
    }

    private static T WithGrid<T>(Func<GridForm, T> func) =>
        StaThread.Run(() =>
        {
            using var form = new GridForm();
            form.Grid.SelectedObject = new Sample();
            form.Show();
            Application.DoEvents();
            return func(form);
        });

    private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static object? GetProperty(object obj, string name) =>
        obj.GetType().GetProperty(name, InstanceMembers)!.GetValue(obj);

    private static FieldInfo GetField(object obj, string name) =>
        obj.GetType().GetField(name, InstanceMembers)!;

    private static void Invoke(object obj, string name, params object[] args) =>
        obj.GetType().GetMethod(name, InstanceMembers)!.Invoke(obj, args);

    [Test]
    public async Task SetDeviceDpi_ChangesControlDpi()
    {
        var deviceDpi = StaThread.Run(static () =>
        {
            using var control = new Control();
            WinFormsAccessors.SetDeviceDpi(control, 192);
            return GetProperty(control, "DeviceDpiInternal"); // DeviceDpi is changed only in the per-monitor aware process.
        });

        await Assert.That(deviceDpi).IsEqualTo(192);
    }

    [Test]
    public async Task SetOriginalDeviceDpi_ChangesOriginalDpi()
    {
        var deviceDpi = StaThread.Run(static () =>
        {
            using var control = new Control();
            WinFormsAccessors.SetOriginalDeviceDpi(control, 192);
            return GetProperty(control, "OriginalDeviceDpiInternal");
        });

        await Assert.That(deviceDpi).IsEqualTo(192);
    }

    [Test]
    public async Task UpdateToolTip_ChangesActiveItem()
    {
        var isActive = WithGrid(static form =>
        {
            var item = form.ToolStrip.Items[0];
            WinFormsAccessors.CurrentlyActiveTooltipItem(form.ToolStrip) = null;
            WinFormsAccessors.UpdateToolTip(form.ToolStrip, item, false);
            return ReferenceEquals(WinFormsAccessors.CurrentlyActiveTooltipItem(form.ToolStrip), item);
        });

        await Assert.That(isActive).IsTrue();
    }

    [Test]
    public async Task RescaleConstants_KeepsCustomToolStripItems()
    {
        var areSame = WithGrid(static form =>
        {
            ToolStripItem[] items = [.. form.ToolStrip.Items.Cast<ToolStripItem>()];
            WinFormsAccessors.RescaleConstants(form.Grid);
            return items.SequenceEqual(form.ToolStrip.Items.Cast<ToolStripItem>());
        });

        await Assert.That(areSame).IsTrue();
    }

    private readonly record struct ToolStripHeight(int Expected, int Actual);

    [Test]
    public async Task ToolStripButtonPaddingY_FitsToolStripToImages()
    {
        // WinForms adds it to the image height.
        const int defaultPadding = 9;

        var height = WithGrid(static form =>
            new ToolStripHeight(form.ToolStrip.ImageScalingSize.Height + form.LogicalToDeviceUnits(defaultPadding), form.ToolStrip.Height));

        await Assert.That(height.Actual).IsEqualTo(height.Expected);
    }

    [Test]
    public async Task ToolStripHeight_DoesNotDependOnOtherGrids()
    {
        var height = WithGrid(static form =>
        {
            var expected = form.ToolStrip.Height;

            // WinForms shares it between all grids, so the grid on the display with another DPI changes it.
            typeof(PropertyGrid).GetField("s_normalButtonSize", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, new Size(1, 1));
            form.Width += 50;

            return new ToolStripHeight(expected, form.ToolStrip.Height);
        });

        await Assert.That(height.Actual).IsEqualTo(height.Expected);
    }

    private readonly record struct ImageSize(Size Expected, Size Actual);

    [Test]
    public async Task ImageScalingSize_IsRestoredWhenToolStripIsCreated()
    {
        var imageSize = StaThread.Run(static () =>
        {
            using var form = new GridForm();
            var expected = form.ToolStrip.ImageScalingSize;

            // WinForms does the same on toolbar creation if window DPI differs from the system one.
            form.ToolStrip.ImageScalingSize = new Size(1, 1);
            form.Show();

            return new ImageSize(expected, form.ToolStrip.ImageScalingSize);
        });

        await Assert.That(imageSize.Actual).IsEqualTo(imageSize.Expected);
    }

    private readonly record struct ToolStripPadding(int Before, int After);

    [Test]
    public async Task ToolStripButtonPaddingY_IsKeptWhenDpiIsAppliedAgain()
    {
        var padding = WithGrid(static form =>
        {
            var before = WinFormsAccessors.ToolStripButtonPaddingY(form.Grid);
            Invoke(form.Grid, "ApplyDpi");
            return new ToolStripPadding(before, WinFormsAccessors.ToolStripButtonPaddingY(form.Grid));
        });

        await Assert.That(padding.After).IsEqualTo(padding.Before);
    }

    [Test]
    public async Task SetLines_ChangesHelpPaneLines()
    {
        var lines = WithGrid(static form =>
        {
            WinFormsAccessors.SetLines(form.HelpPane, 5);
            return WinFormsAccessors.GetLines(form.HelpPane);
        });

        await Assert.That(lines).IsEqualTo(5);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SetUserSized_ChangesHelpPane(bool userSized)
    {
        var actual = WithGrid(form =>
        {
            WinFormsAccessors.SetUserSized(form.HelpPane, userSized);
            return GetProperty(form.HelpPane, "UserSized");
        });

        await Assert.That(actual).IsEqualTo(userSized);
    }

    [Test]
    public async Task GetEditTextBox_ReturnsEditorOfTheGrid()
    {
        var isEditor = WithGrid(static form =>
            WinFormsAccessors.GetEditTextBox(form.View) is TextBox textBox && form.View.Contains(textBox));

        await Assert.That(isEditor).IsTrue();
    }

    [Test]
    public async Task Constructor_ReplacesServiceProvider()
    {
        var isReplaced = WithGrid(static form => GetProperty(form.View, "ServiceProvider") is PropertyGridExServiceProvider);

        await Assert.That(isReplaced).IsTrue();
    }

    [Test]
    public async Task GetValuePaintIndent_IsPositive()
    {
        var indent = WithGrid(static form => WinFormsAccessors.GetValuePaintIndent(form.View));

        await Assert.That(indent).IsGreaterThan(0);
    }

    private readonly record struct RowHeight(int Expected, int Actual);

    [Test]
    public async Task GetRowHeight_ReturnsHeightOfTheCell()
    {
        var height = WithGrid(static form =>
            new RowHeight(WinFormsAccessors.GetRectangle(form.View, 1, ValueColumn).Height, WinFormsAccessors.GetRowHeight(form.View)));

        await Assert.That(height.Actual).IsGreaterThan(0);
        await Assert.That(height.Actual).IsEqualTo(height.Expected);
    }

    [Test]
    public async Task EnsurePendingChangesCommitted_SucceedsWithoutChanges()
    {
        var isCommitted = WithGrid(static form => WinFormsAccessors.EnsurePendingChangesCommitted(form.View));

        await Assert.That(isCommitted).IsTrue();
    }

    private readonly record struct Position(Point Expected, Point Actual);

    [Test]
    public async Task FindPosition_ReturnsCellOfTheRectangle()
    {
        var position = WithGrid(static form =>
        {
            var row  = form.GetRow(nameof(Sample.Text));
            var cell = WinFormsAccessors.GetRectangle(form.View, row, ValueColumn);
            return new Position(
                new Point(ValueColumn, row),
                WinFormsAccessors.FindPosition(form.View, cell.Left + cell.Width / 2, cell.Top + cell.Height / 2));
        });

        await Assert.That(position.Actual).IsEqualTo(position.Expected);
    }

    private readonly record struct Splitter(bool IsAtNewPosition, bool IsAtEdge);

    [Test]
    public async Task MoveSplitterTo_MovesSplitter()
    {
        var splitter = WithGrid(static form =>
        {
            WinFormsAccessors.MoveSplitterTo(form.View, 150);
            return new Splitter(WinFormsAccessors.SplitterInside(form.View, 150), WinFormsAccessors.SplitterInside(form.View, 5));
        });

        await Assert.That(splitter.IsAtNewPosition).IsTrue();
        await Assert.That(splitter.IsAtEdge).IsFalse();
    }

    [Test]
    public async Task CreateDropDownHolder_FitsDropDownHolderField()
    {
        var isAssignable = WithGrid(static form =>
        {
            using var dropDown = (Form)WinFormsAccessors.CreateDropDownHolder(form.View);
            return GetField(form.View, "_dropDownHolder").FieldType.IsInstanceOfType(dropDown);
        });

        await Assert.That(isAssignable).IsTrue();
    }

    [Test]
    public async Task MoveDropDownToGridDisplay_CreatesDropDown()
    {
        var isCreated = WithGrid(static form =>
        {
            GetField(form.View, "_dropDownHolder").SetValue(form.View, null);
            Invoke(form.Grid, "MoveDropDownToGridDisplay");
            return GetField(form.View, "_dropDownHolder").GetValue(form.View) is Form { IsHandleCreated: true };
        });

        await Assert.That(isCreated).IsTrue();
    }

    private readonly record struct DropDownList(bool IsReset, bool IsDisposed);

    [Test]
    public async Task MoveDropDownToGridDisplay_ResetsList()
    {
        var dropDownList = WithGrid(static form =>
        {
            var list = (ListBox)GetProperty(form.View, "DropDownListBox")!;
            Invoke(form.Grid, "MoveDropDownToGridDisplay");
            return new DropDownList(GetField(form.View, "_listBox").GetValue(form.View) is null, list.IsDisposed);
        });

        await Assert.That(dropDownList.IsReset).IsTrue();
        await Assert.That(dropDownList.IsDisposed).IsTrue();
    }

    private const uint WM_KEYDOWN = 0x0100;

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    // Drop-down list is closed and its selected item is committed if another window is activated, e.g., by the user.
    private sealed class DeactivationWatcher : NativeWindow, IDisposable
    {
        private const int WM_ACTIVATE = 0x0006;

        private readonly GridForm _form;
        private readonly ListBox _list;

        public bool IsDeactivated { get; private set; }

        public DeactivationWatcher(GridForm form, ListBox list)
        {
            _form = form;
            _list = list;
            _list.ParentChanged += delegate
            {
                if (Handle == IntPtr.Zero && _list.Parent is { } dropDownHolder)
                {
                    AssignHandle(dropDownHolder.Handle);
                }
            };
        }

        protected override void WndProc(ref Message m)
        {
            // Enter closes the list by activating the form.
            IsDeactivated |= m.Msg == WM_ACTIVATE && m.WParam == IntPtr.Zero && m.LParam != _form.Handle && _list.Parent is { Visible: true };
            base.WndProc(ref m);
        }

        public void Dispose() =>
            ReleaseHandle();
    }

    private readonly record struct ListAttempt<T>(T Result, bool IsDeactivated);

    // Starts over with the new grid if the list is closed by activating another window.
    private static T WithDropDownList<T>(Func<GridForm, ListBox, T> func)
    {
        const int maxAttempts = 10;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var listAttempt = WithGrid(form =>
            {
                var list = (ListBox)WinFormsAccessors.GetDropDownListBox(form.View);
                using var watcher = new DeactivationWatcher(form, list);
                return new ListAttempt<T>(func(form, list), watcher.IsDeactivated);
            });

            if (!listAttempt.IsDeactivated)
            {
                return listAttempt.Result;
            }
        }

        throw new InvalidOperationException("Drop-down list is closed by activating another window on every attempt.");
    }

    private readonly record struct ListBrowsing(bool IsOpen, int SelectedIndex, DayOfWeek Day);

    private readonly record struct ListResult(ListBrowsing Browsing, bool IsClosedByKey, DayOfWeek Day);

    [Test]
    [Arguments(Keys.Up,       Keys.Enter,  2, DayOfWeek.Tuesday)]
    [Arguments(Keys.Down,     Keys.Enter,  4, DayOfWeek.Thursday)]
    [Arguments(Keys.Down,     Keys.F4,     4, DayOfWeek.Thursday)]
    [Arguments(Keys.Down,     Keys.Escape, 4, DayOfWeek.Wednesday)]
    [Arguments(Keys.PageDown, Keys.Enter,  6, DayOfWeek.Saturday)]
    [Arguments(Keys.End,      Keys.Enter,  6, DayOfWeek.Saturday)]
    public async Task DropDownList_CommitsOnlyChosenValue(Keys browseKey, Keys closeKey, int expectedIndex, DayOfWeek expectedDay)
    {
        const int maxTicks = 250;

        var result = WithDropDownList((form, list) =>
        {
            var sample = (Sample)form.Grid.SelectedObject!;
            var browsing = new ListBrowsing();
            var isClosedByKey = true;
            var step = 0;
            var ticks = 0;

            sample.Day = DayOfWeek.Wednesday;

            // Closes the list, as the main window does for some of the properties.
            form.Grid.PropertyValueChanged += delegate { form.Grid.Refresh(); };

            // The drop-down button, which F4 depends on, is shown only in the focused grid.
            form.Grid.Focus();
            form.Grid.SelectedGridItem = (GridItem)WinFormsAccessors.GetGridEntryFromRow(form.View, form.GetRow(nameof(Sample.Day)))!;

            // F4Selection returns only when the list is closed. Timer tick might come before the posted key is processed.
            using var timer = new Timer { Interval = 20 };
            timer.Tick += delegate
            {
                var isReady = step switch
                {
                    0 => IsOpen(),
                    1 => list.SelectedIndex != (int)DayOfWeek.Wednesday,
                    _ => !IsOpen()
                };

                if (!isReady && ++ticks < maxTicks)
                {
                    return;
                }

                ticks = 0;

                switch (step++)
                {
                    case 0:
                        Press(browseKey);
                        break;
                    case 1:
                        browsing = new ListBrowsing(IsOpen(), list.SelectedIndex, sample.Day);
                        Press(closeKey);
                        break;
                    default:
                        // The last tick may come after the list is closed.
                        isClosedByKey = !IsOpen();
                        Invoke(form.View, "CloseDropDown");
                        break;
                }
            };
            timer.Start();

            Invoke(form.View, "F4Selection", true);

            return new ListResult(browsing, isClosedByKey, sample.Day);

            bool IsOpen() =>
                GetField(form.View, "_dropDownHolder").GetValue(form.View) is Form { Visible: true };

            void Press(Keys key) =>
                PostMessage(list.Handle, WM_KEYDOWN, (IntPtr)(int)key, IntPtr.Zero);
        });

        await Assert.That(result).IsEqualTo(new ListResult(new ListBrowsing(true, expectedIndex, DayOfWeek.Wednesday), true, expectedDay));
    }

    private readonly record struct ListRows(int Count, int Visible);

    [Test]
    public async Task DropDownList_ShowsAllPixelFormats()
    {
        var rows = WithDropDownList(static (form, list) =>
        {
            var listRows = new ListRows();

            form.Grid.Focus();
            form.Grid.SelectedGridItem = (GridItem)WinFormsAccessors.GetGridEntryFromRow(form.View, form.GetRow(nameof(Sample.PixelFormat)))!;

            // F4Selection returns only when the list is closed.
            using var timer = new Timer { Interval = 20 };
            timer.Tick += delegate
            {
                listRows = new ListRows(list.Items.Count, list.ClientSize.Height / list.ItemHeight);
                Invoke(form.View, "CloseDropDown");
            };
            timer.Start();

            Invoke(form.View, "F4Selection", true);

            return listRows;
        });

        await Assert.That(rows.Count).IsEqualTo(Enum.GetValues<ImagePixelFormat>().Length);
        await Assert.That(rows.Visible).IsGreaterThanOrEqualTo(rows.Count);
    }

    private readonly record struct CheckBoxToggling(bool Pressed, bool Held, bool PressedAgain);

    [Test]
    [Arguments(Keys.Space)]
    [Arguments(Keys.F4)]
    public async Task CheckBox_IsToggledOncePerKeyPress(Keys key)
    {
        const int previousKeyState = 1 << 30;

        var toggling = WithGrid(form =>
        {
            form.Grid.SelectedGridItem = (GridItem)WinFormsAccessors.GetGridEntryFromRow(form.View, form.GetRow(nameof(Sample.Check)))!;

            return new CheckBoxToggling(Press(0), Press(previousKeyState), Press(0));

            bool Press(int keyState)
            {
                PostMessage(form.View.Handle, WM_KEYDOWN, (IntPtr)(int)key, (IntPtr)keyState);
                Application.DoEvents();
                return ((Sample)form.Grid.SelectedObject!).Check;
            }
        });

        await Assert.That(toggling).IsEqualTo(new CheckBoxToggling(true, true, false));
    }

    [Test]
    public async Task DetailsTextBox_ReturnsErrorDetails()
    {
        // UI service recognizes the dialog by this name.
        const string dialogTypeName = "System.Windows.Forms.PropertyGridInternal.GridErrorDialog";

        var details = WithGrid(static form =>
        {
            var dialogType = typeof(PropertyGrid).Assembly.GetType(dialogTypeName, true)!;
            using var dialog = (Form)Activator.CreateInstance(dialogType, form.Grid)!;
            dialogType.GetProperty("Details")!.SetValue(dialog, "error");
            return WinFormsAccessors.DetailsTextBox(dialog).Text;
        });

        await Assert.That(details).IsEqualTo("error");
    }

    [Test]
    public async Task GridView_UsesCustomErrorDialog()
    {
        // The grid view calls this method to find out who shows the error dialog.
        var service = WithGrid(static form =>
        {
            var arguments = new object?[1];
            typeof(Control).GetMethod("TryGetService", InstanceMembers)!.MakeGenericMethod(typeof(IUIService)).Invoke(form.View, arguments);
            return arguments[0];
        });

        await Assert.That(service).IsTypeOf<PropertyGridExUIService>();
    }

    private readonly record struct ResetResult(string Text, object? OldValue);

    [Test]
    public async Task ResetMenuItem_RestoresDefaultValue()
    {
        var result = WithGrid(static form =>
        {
            object? oldValue = null;
            form.Grid.PropertyValueChanged += (_, e) => oldValue = e.OldValue;
            Invoke(form.Grid, "ResetMenuItemClickFor", WinFormsAccessors.GetGridEntryFromRow(form.View, form.GetRow(nameof(Sample.Text)))!);
            return new ResetResult(((Sample)form.Grid.SelectedObject!).Text, oldValue);
        });

        await Assert.That(result.Text).IsEqualTo("default");
        await Assert.That(result.OldValue).IsEqualTo("value");
    }
}
