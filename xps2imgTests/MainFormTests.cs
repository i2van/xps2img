using System;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Progress;

using Xps2ImgUI;
using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;

using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2ImgTests;

[NotInParallel(nameof(WinFormsAccessorsTests))]
public sealed class MainFormTests
{
    private const string OldTitle = "Statistics of the previous conversion";

    // Dropped file should exist.
    private static readonly string OldFile = typeof(MainForm).Assembly.Location;
    private static readonly string NewFile = typeof(MainFormTests).Assembly.Location;

    private readonly record struct State(string? SrcFile, bool IgnoreExisting, bool CanResume, bool IsOldTitle, bool HasElapsedTime, bool IsResetEnabled);

    private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.NonPublic;

    private static T GetField<T>(object obj, string name) =>
        (T)obj.GetType().GetField(name, InstanceMembers)!.GetValue(obj)!;

    private static void SetProperty(Xps2ImgModel model, string name, object value) =>
        typeof(Xps2ImgModel).GetProperty(name, InstanceMembers | BindingFlags.Public)!.SetValue(model, value);

    // Property setter keeps code of the failed conversion.
    private static void SetExitCode(Xps2ImgModel model, int exitCode) =>
        typeof(Xps2ImgModel).GetField("_processExitCode", InstanceMembers)!.SetValue(model, exitCode);

    private static void Invoke(MainForm form, string name, params object?[] args) =>
        typeof(MainForm).GetMethod(name, InstanceMembers)!.Invoke(form, args);

    private static T WithForm<T>(Func<MainForm, T> func) =>
        StaThread.Run(() =>
        {
            using var form = new MainForm();
            try
            {
                Invoke(form, "AdjustPropertyGrid"); // Called on load.
                return func(form);
            }
            finally
            {
                Invoke(form, "OnClosed", EventArgs.Empty); // Not called for the form which is not shown, so it would be localized after the test.
            }
        });

    private static State GetStateAfter(Action<MainForm> action, bool hasDocument = true) =>
        WithForm(form =>
        {
            form.Model = new Xps2ImgModel(new UIOptions { SrcFile = hasDocument ? OldFile : null, IgnoreExisting = hasDocument });

            var estimated = GetField<Estimated>(form, "_estimated");

            if (hasDocument)
            {
                InterruptConversion(form.Model);
                estimated.Calculate(50, true);
                form.Text = OldTitle;
            }

            action(form);

            var toolStrip = form.Controls.Find("settingsPropertyGrid", true).Single().Controls.OfType<ToolStrip>().First();
            var resetButton = toolStrip.Items.OfType<ToolStripSplitButton>().First();

            return new State(form.Model.SrcFile, form.Model.IgnoreExisting, form.Model.CanResume, form.Text == OldTitle, !estimated.IsNone, resetButton.Enabled);
        });

    private static void InterruptConversion(Xps2ImgModel model)
    {
        var processLastPages = typeof(Xps2ImgModel).GetField("_processLastConvertedPage", InstanceMembers)!;
        processLastPages.SetValue(model, Array.CreateInstance(processLastPages.FieldType.GetElementType()!, 0));

        typeof(Xps2ImgModel).GetField("_processedIntervals", InstanceMembers)!.SetValue(model, new BitArray(1));

        if (!model.CanResume)
        {
            throw new InvalidOperationException("Conversion cannot be resumed.");
        }
    }

    private static void Drop(MainForm form, string file)
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { file });
        Invoke(form, "MainFormDragDrop", form, new DragEventArgs(data, 0, 0, 0, DragDropEffects.Copy, DragDropEffects.Copy));
    }

    [Test]
    public async Task DropOtherDocument_ResetsStateOfPreviousDocument() =>
        await Assert.That(GetStateAfter(static form => Drop(form, NewFile)))
            .IsEqualTo(new State(NewFile, IgnoreExisting: false, CanResume: false, IsOldTitle: false, HasElapsedTime: false, IsResetEnabled: true));

    [Test]
    public async Task DropSameDocument_KeepsIgnoreExistingAndStatistics() =>
        await Assert.That(GetStateAfter(static form => Drop(form, OldFile.ToUpperInvariant())))
            .IsEqualTo(new State(OldFile.ToUpperInvariant(), IgnoreExisting: true, CanResume: false, IsOldTitle: true, HasElapsedTime: true, IsResetEnabled: true));

    [Test]
    public async Task DropSameDocumentWithRelativePath_KeepsIgnoreExistingAndStatistics() =>
        await Assert.That(GetStateAfter(static form =>
            {
                form.Model.SrcFile = Path.GetRelativePath(Environment.CurrentDirectory, OldFile);
                Drop(form, OldFile);
            }))
            .IsEqualTo(new State(OldFile, IgnoreExisting: true, CanResume: false, IsOldTitle: true, HasElapsedTime: true, IsResetEnabled: true));

    [Test]
    public async Task DropDocument_EnablesReset() =>
        await Assert.That(GetStateAfter(static form => Drop(form, NewFile), hasDocument: false).IsResetEnabled).IsTrue();

    [Test]
    public async Task ResetParameters_ResetsStateOfPreviousDocument() =>
        await Assert.That(GetStateAfter(static form => Invoke(form, "ResetByCategory", Options.Categories.Parameters, false)))
            .IsEqualTo(new State(null, IgnoreExisting: false, CanResume: false, IsOldTitle: false, HasElapsedTime: false, IsResetEnabled: false));

    [Test]
    public async Task ResetOptions_KeepsStatistics() =>
        await Assert.That(GetStateAfter(static form => Invoke(form, "ResetByCategory", Options.Categories.Options, false)))
            .IsEqualTo(new State(OldFile, IgnoreExisting: false, CanResume: false, IsOldTitle: true, HasElapsedTime: true, IsResetEnabled: true));

    [Test]
    public async Task ResetAll_ResetsStateOfPreviousDocument() =>
        await Assert.That(GetStateAfter(static form => Invoke(form, "ResetAll")))
            .IsEqualTo(new State(null, IgnoreExisting: false, CanResume: false, IsOldTitle: false, HasElapsedTime: false, IsResetEnabled: false));

    [Test]
    public async Task LoadSettings_KeepsLoadedOptionsAndResetsStatistics() =>
        await Assert.That(GetStateAfter(static form => form.Model = new Xps2ImgModel(new UIOptions { SrcFile = NewFile, IgnoreExisting = true })))
            .IsEqualTo(new State(NewFile, IgnoreExisting: true, CanResume: false, IsOldTitle: false, HasElapsedTime: false, IsResetEnabled: true));

    private static T WithShownForm<T>(FormWindowState windowState, Func<MainForm, T> func, Action<MainForm>? prepare = null) =>
        StaThread.Run(() =>
        {
            // Required option is not focused and updates are not checked.
            using var form = new MainForm { Opacity = 0, ShowInTaskbar = false, WindowState = windowState };
            form.Model = new Xps2ImgModel(new UIOptions { SrcFile = OldFile });
            GetField<Preferences>(form, "_preferences").CheckForUpdates = Preferences.CheckInterval.Never;
            prepare?.Invoke(form);

            form.Show();
            Application.DoEvents(); // Size is adjusted when the form is shown.

            var result = func(form);
            form.Close();
            return result;
        });

    private static Rectangle GetWorkingArea(Form form) =>
        Screen.FromControl(form).WorkingArea;

    private static void Restore(MainForm form) =>
        Invoke(form, "WndProc", Message.Create(form.Handle, (int)Win32Utils.Messages.WM_SYSCOMMAND, Win32Utils.Consts.SC_RESTORE, IntPtr.Zero));

    private static void EndMove(MainForm form) =>
        Invoke(form, "OnResizeEnd", EventArgs.Empty);

    private readonly record struct AdjustedSize(Size Expected, Size Actual, bool IsInWorkingArea);

    [Test]
    [Arguments(-100, -200, true)]
    [Arguments(50, 50, true)]
    [Arguments(-100, -200, false)]
    [Arguments(50, 50, false)]
    public async Task Size_IsAdjustedToDisplay(int widthDelta, int heightDelta, bool isRestored)
    {
        var size = WithShownForm(FormWindowState.Normal, form =>
        {
            var expected = form.Size;
            form.Size += new Size(widthDelta, heightDelta);
            (isRestored ? (Action<MainForm>)Restore : EndMove)(form);
            return new AdjustedSize(expected, form.Size, GetWorkingArea(form).Contains(form.Bounds));
        });

        await Assert.That(size.Actual).IsEqualTo(size.Expected);
        await Assert.That(size.IsInWorkingArea).IsTrue();
    }

    [Test]
    public async Task Size_IsAdjustedAfterMinimizedStart()
    {
        var size = WithShownForm(FormWindowState.Minimized, static form =>
        {
            form.WindowState = FormWindowState.Normal;
            form.Activate();
            Application.DoEvents();

            var actual = form.Size;
            Restore(form);
            return new AdjustedSize(form.Size, actual, GetWorkingArea(form).Contains(form.Bounds));
        });

        await Assert.That(size.Actual).IsEqualTo(size.Expected);
    }

    private readonly record struct RestoredBounds(Rectangle Expected, Rectangle Actual);

    [Test]
    [Arguments(FormWindowState.Normal)]
    [Arguments(FormWindowState.Minimized)]
    public async Task WindowWithoutSavedLocation_IsCenteredOnStart(FormWindowState windowState)
    {
        var bounds = WithShownForm(windowState, static form =>
        {
            form.WindowState = FormWindowState.Normal;
            form.Activate();
            Application.DoEvents();

            var actual = form.Bounds;
            Restore(form);
            return new RestoredBounds(form.Bounds, actual);
        }, prepare: static form => form.Size -= new Size(100, 200)); // Height might be limited by the small display, so width is adjusted as well.

        await Assert.That(bounds.Actual).IsEqualTo(bounds.Expected);
    }

    private const uint SW_SHOWNOACTIVATE = 4;
    private const uint SW_MINIMIZE = 6;
    private const uint SW_RESTORE = 9;

    private static void ShowWindow(MainForm form, uint command)
    {
        ShowWindow(form.Handle, command);
        Application.DoEvents();
    }

    private static void ShowWindowFromAnotherThread(MainForm form, uint command)
    {
        var handle = form.Handle;
        var task = Task.Run(() => ShowWindow(handle, command));

        while (!task.IsCompleted)
        {
            Application.DoEvents();
        }

        task.GetAwaiter().GetResult();
        Application.DoEvents();
    }

    private static void ShowWindow(IntPtr handle, uint command) =>
        typeof(Win32Utils).GetMethod("ShowWindow", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [handle, command]);

    [Test]
    [MatrixDataSource]
    public async Task MinimizedWindow_IsRestoredToIntendedBounds(
        [Matrix(FormWindowState.Normal, FormWindowState.Minimized)] FormWindowState startState,
        [Matrix(true, false)] bool hasSavedLocation,
        [Matrix(true, false)] bool isCommandLineVisible,
        [Matrix(SW_RESTORE, SW_SHOWNOACTIVATE)] uint showCommand)
    {
        var actual = WithShownForm(startState, form =>
        {
            ShowWindow(form, SW_MINIMIZE);
            ShowWindow(form, showCommand);
            return form.Bounds;
        }, Prepare);

        var expected = WithShownForm(FormWindowState.Normal, form =>
        {
            // Window is centered on the display with the mouse pointer, which might be moved to another one.
            form.Location = Screen.FromRectangle(actual).WorkingArea.Location;
            Application.DoEvents();
            Restore(form);
            Application.DoEvents();
            return hasSavedLocation ? new Rectangle(GetWorkingArea(form).Location, form.Size) : form.Bounds;
        }, Prepare);

        await Assert.That(actual).IsEqualTo(expected);

        void Prepare(MainForm form)
        {
            Invoke(form, "set_IsCommandLineVisible", isCommandLineVisible);

            if (hasSavedLocation)
            {
                Invoke(form, "SetFormState", form, new FormState { Location = Screen.PrimaryScreen!.WorkingArea.Location });
            }
        }
    }

    [Test]
    public async Task Window_IsNotAdjustedBeforeItsBoundsAreRestored() =>
        await Assert.That(WithShownForm(FormWindowState.Normal, static form =>
        {
            var size = form.Size;
            ShowWindow(form, SW_MINIMIZE);
            var minimizedSize = form.Size;
            var isPostponed = true;

            // Window restored by another thread might be in the normal state before its bounds are updated.
            form.SizeChanged += delegate
            {
                if (form.WindowState == FormWindowState.Normal && form.Size == minimizedSize)
                {
                    Invoke(form, "FitSize");
                    isPostponed &= GetField<bool>(form, "_isGridLayoutPending");
                }
            };
            ShowWindowFromAnotherThread(form, SW_RESTORE);
            return isPostponed && form.Size == size;
        })).IsTrue();

    [Test]
    public async Task WindowMinimizedBeforeCentering_IsCenteredWhenRestored()
    {
        var bounds = WithShownForm(FormWindowState.Normal, static form =>
        {
            Restore(form);
            var expected = form.Bounds;

            form.Location = GetWorkingArea(form).Location;
            ShowWindow(form, SW_MINIMIZE);
            Invoke(form, "RestoreSizeAndCenter");
            ShowWindow(form, SW_RESTORE);
            return new RestoredBounds(expected, form.Bounds);
        });

        await Assert.That(bounds.Actual).IsEqualTo(bounds.Expected);
    }

    [Test]
    public async Task TitleDoubleClick_IsSameAsRestore()
    {
        var bounds = WithShownForm(FormWindowState.Normal, static form =>
        {
            Restore(form);
            var expected = form.Bounds;

            form.Bounds = new Rectangle(GetWorkingArea(form).Location, form.Size - new Size(100, 200));
            Invoke(form, "WndProc", Message.Create(form.Handle, (int)Win32Utils.Messages.WM_NCLBUTTONDBLCLK, (IntPtr)Win32Utils.Consts.HTCAPTION, IntPtr.Zero));
            return new RestoredBounds(expected, form.Bounds);
        });

        await Assert.That(bounds.Actual).IsEqualTo(bounds.Expected);
    }

    [Test]
    public async Task WindowMovedAfterMinimizedStart_IsNotCentered() =>
        await Assert.That(WithShownForm(FormWindowState.Minimized, static form =>
        {
            // Messages are not processed, so the window is not centered before it is moved.
            form.WindowState = FormWindowState.Normal;
            Invoke(form, "OnResizeBegin", EventArgs.Empty);
            var location = GetWorkingArea(form).Location;
            form.Location = location;
            EndMove(form);
            Application.DoEvents();
            return form.Location == location;
        })).IsTrue();

    [Test]
    [Arguments(FormWindowState.Normal, true)]
    [Arguments(FormWindowState.Minimized, false)]
    public async Task WindowLocation_IsSavedOnlyAfterCentering(FormWindowState windowState, bool expected) =>
        await Assert.That(WithShownForm(windowState, static form => ((MainForm.Settings)form.GetSettings()).MainFormState is not null))
            .IsEqualTo(expected);

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AdjustedWindow_IsMovedInsideWorkingArea(bool isAtTopLeft)
    {
        const int offset = 50;

        await Assert.That(WithShownForm(FormWindowState.Normal, form =>
        {
            var workingArea = GetWorkingArea(form);
            form.Size -= new Size(100, 200);
            form.Location = isAtTopLeft
                ? new Point(workingArea.Left - offset, workingArea.Top - offset)
                : new Point(workingArea.Right - form.Width + offset, workingArea.Bottom - form.Height + offset);
            EndMove(form);
            return workingArea.Contains(form.Bounds);
        })).IsTrue();
    }

    [Test]
    public async Task ShowCommandLine_KeepsWindowInWorkingArea() =>
        await Assert.That(WithShownForm(FormWindowState.Normal, static form =>
        {
            Invoke(form, "set_IsCommandLineVisible", false);

            var workingArea = GetWorkingArea(form);
            form.Top = workingArea.Bottom - form.Height;
            Invoke(form, "set_IsCommandLineVisible", true);
            return workingArea.Contains(form.Bounds);
        })).IsTrue();

    private readonly record struct Progress(bool IsInTitle, int Percent);
    private readonly record struct ProgressState(Progress OnIgnoredError, Progress AfterIgnoredError, Progress OnCompletion, Progress AfterCompletion, Progress AfterFailure);

    [Test]
    public async Task Progress_IsShownOnlyWhileConversionIsRunning()
    {
        // Taskbar COM object belongs to the thread, so the same form is used.
        var progressState = WithForm(static form =>
        {
            // Error message box is not shown if application should be closed after successful conversion.
            form.Model = new Xps2ImgModel(new UIOptions { SrcFile = OldFile, PostAction = PostAction.Exit });
            SetProperty(form.Model, "IsProgressStarted", true);

            StartConversion(form);
            ReportProgress(form, 50);
            ReportError(form);
            var onIgnoredError = GetProgress(form);

            ReportProgress(form, 60);
            var afterIgnoredError = GetProgress(form);

            Complete(form, ReturnCode.InternalOK);
            var onCompletion = GetProgress(form);

            ReportProgress(form, 70);
            var afterCompletion = GetProgress(form);

            StartConversion(form);
            ReportProgress(form, 50);
            SetProperty(form.Model, nameof(Xps2ImgModel.IsRunning), false);
            ReportError(form); // Exit code is set on completion here, so message box is not shown.
            ReportProgress(form, 60);
            Complete(form, ReturnCode.Failed);
            var afterFailure = GetProgress(form);

            return form.IsDisposed
                    ? throw new InvalidOperationException("Form is closed.")
                    : new ProgressState(onIgnoredError, afterIgnoredError, onCompletion, afterCompletion, afterFailure);
        });

        await Assert.That(progressState).IsEqualTo(new ProgressState(
            OnIgnoredError: new Progress(true, 50),
            AfterIgnoredError: new Progress(true, 60),
            OnCompletion: new Progress(false, 0),
            AfterCompletion: new Progress(false, 0),
            AfterFailure: new Progress(false, 0)));

        static void StartConversion(MainForm form)
        {
            SetProperty(form.Model, nameof(Xps2ImgModel.IsRunning), true);
            SetExitCode(form.Model, ReturnCode.InternalOK);
            typeof(Xps2ImgModel).GetField("_errorPages", InstanceMembers)!.SetValue(form.Model, new BitArray(1));
            typeof(MainForm).GetField("_isConversionActive", InstanceMembers)!.SetValue(form, true);
            GetField<Timer>(form, "_elapsedTimer").Start();
        }

        static void ReportError(MainForm form) =>
            Invoke(form, "ErrorDataReceived", form.Model, new ConversionErrorEventArgs("Image is in use."));

        static void ReportProgress(MainForm form, int percent)
        {
            var wmProgress = (uint)typeof(MainForm).GetField("WmProgress", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;

            form.Handle.PostMessage(wmProgress, new ConversionProgressEventArgs(percent, 1, "1/2", "1.png"));
            Application.DoEvents();
        }

        static void Complete(MainForm form, int exitCode)
        {
            SetExitCode(form.Model, exitCode);
            SetProperty(form.Model, nameof(Xps2ImgModel.IsRunning), false);
            Invoke(form, "Completed", form.Model, EventArgs.Empty);
        }

        static Progress GetProgress(MainForm form) =>
            new Progress(form.Text.Contains("1.png"), GetField<ProgressBar>(form, "progressBar").Value);
    }

    [Test]
    [Arguments(false, true, ReturnCode.InternalOK, true)]
    [Arguments(false, true, ReturnCode.Failed, false)]
    [Arguments(false, true, ReturnCode.UserCancelled, false)]
    [Arguments(false, false, ReturnCode.InternalOK, false)]
    [Arguments(true, false, ReturnCode.InternalOK, true)]
    [Arguments(true, true, ReturnCode.Failed, false)]
    public async Task ShutdownRequested_OnlyAfterSuccessfulConversion(bool isBatch, bool isProgressStarted, int exitCode, bool expected)
    {
        using var model = new Xps2ImgModel(new UIOptions { SrcFile = OldFile, Batch = isBatch, PostAction = PostAction.Shutdown });
        SetProperty(model, "IsProgressStarted", isProgressStarted);
        SetExitCode(model, exitCode);

        await Assert.That(model.ShutdownRequested).IsEqualTo(expected);
    }

    [Test]
    public async Task ResumeFailedToOpenDocument_KeepsProcessedPages()
    {
        const int pagesProcessed = 5;

        using var model = new Xps2ImgModel(new UIOptions { SrcFile = OldFile + ".missing", ProcessorsNumber = 1 });
        InterruptConversion(model);
        typeof(Xps2ImgModel).GetField("_pagesProcessed", InstanceMembers)!.SetValue(model, pagesProcessed);

        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        model.Completed += delegate { completed.SetResult(); };

        model.Launch(ConversionType.Resume);
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(30));

        await Assert.That(model.PagesProcessedTotal).IsEqualTo(pagesProcessed);
        await Assert.That(model.CanResume).IsTrue();
    }
}
