using System;
using System.Collections;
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
