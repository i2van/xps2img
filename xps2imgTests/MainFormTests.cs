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
}
