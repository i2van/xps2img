using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

using CommandLine;

using Windows7.Dialogs;

using Xps2Img.Shared.CommandLine;
using Xps2Img.Shared.Diagnostics;
using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Localization;
using Xps2Img.Shared.Setup;
using Xps2Img.Shared.Utils;
using Xps2Img.Shared.Utils.System;
using Xps2Img.Shared.Utils.UI;

using Xps2ImgUI.Controls.PropertyGridEx;
using Xps2ImgUI.Model;
using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;

using ReturnCode = Xps2Img.Shared.CommandLine.CommandLine.ReturnCode;

namespace Xps2ImgUI;

static partial class Program
{
    public const string ProductName = "xps2img";
    
    public static readonly string Xps2ImgExecutable   = Path.Combine(AssemblyInfo.ApplicationFolder, ProductName + ".exe");
    // ReSharper disable once InconsistentNaming
    public static readonly string Xps2ImgUIExecutable = Path.Combine(AssemblyInfo.ApplicationFolder, ProductName + "ui.exe");

    private static bool _isBatchMode;

    [STAThread]
    private static void Main(string[] args)
    {
        try
        {
            MainExec(args);
        }
        catch (Exception ex)
        {
            HandleException(ex);
            Environment.Exit(ReturnCode.Failed);
        }
    }

    private static void MainExec(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        DebugValidation();

        SetupGuard.Enter();
        
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        AppDomain.CurrentDomain.UnhandledException += (sender, e) => HandleException(e.ExceptionObject as Exception);
        Application.ThreadException += (sender, e) => HandleException(e.Exception);

        LocalizationManager.SetUICulture((int)LanguagesSupported.English);
        
        PropertyGridEx.ResourceManager = Resources.Strings.ResourceManager;

        LocalizableTypeDescriptionProviderInstaller.AddProvider<Preferences>(typeof(Resources.Strings));
        LocalizableTypeDescriptionProviderInstaller.AddProvider<UIOptions>(typeof(Xps2Img.Shared.Resources.Strings));

        Parser.RegisterStringsSource<Xps2Img.Shared.Resources.Strings>();

        string? invalidPathMessage = null;

        var options = Parser.IsUsageRequested(args) ? null : Parser.Parse<UIOptions>(args, Parser.ApplicationName, true, InvalidOptionAction);

        var mainForm = new MainForm { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) };

        SettingsManager.DeserializeSettings(mainForm);

        if (options is not null)
        {
            mainForm.Model = SettingsManager.IsSettingFile(options.SrcFile)
                                ? SettingsManager.LoadSettings(options.SrcFile)
                                : new Xps2ImgModel(options);

            _isBatchMode = options.Batch;

            if (mainForm.Model.IsBatchMode && HasBatchArgumentsError(mainForm.Model, invalidPathMessage))
            {
                return;
            }

            if (_isBatchMode)
            {
                mainForm.WindowState = FormWindowState.Minimized;
            }
        }

        Application.Run(mainForm);

        var model = mainForm.Model;

        if (!model.IsBatchMode)
        {
            SettingsManager.SerializeSettings(mainForm);
        }

        Environment.ExitCode = model.ExitCode;

        if (model.ShutdownRequested)
        {
            SystemManagementUtils.Shutdown(model.ShutdownType);
        }
        #if DEBUG
        else
        {
            Debug.WriteLine("NO SHUTDOWN PENDING");
        }
        #endif

        // Ignored output folder would be replaced with the default one: batch might convert to or delete from the wrong folder.
        void InvalidOptionAction(string propertyName, string message)
        {
            if (propertyName is Options.Properties.SrcFile or Options.Properties.OutDir)
            {
                invalidPathMessage ??= $"{MainForm.GetOptionDisplayName(propertyName)}: {message}";
            }
        }
    }

    // Nobody can fix arguments in batch mode, so exit instead of waiting for user input.
    private static bool HasBatchArgumentsError(Xps2ImgModel model, string? invalidPathMessage)
    {
        if (invalidPathMessage is not null)
        {
            MainForm.WriteToParentConsole(invalidPathMessage.AppendDot());
            Environment.ExitCode = ReturnCode.InvalidArg;
            return true;
        }

        var requiredPropertyName = model.FirstRequiredPropertyName;
        if (string.IsNullOrEmpty(requiredPropertyName))
        {
            return false;
        }

        MainForm.WriteToParentConsole(string.Format(Resources.Strings.SpecifyValueFormat, MainForm.GetOptionDisplayName(requiredPropertyName)).AppendDot());
        Environment.ExitCode = ReturnCode.NoArgs;
        return true;
    }

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetActiveWindow();

    private static void HandleException(Exception? ex)
    {
        var exceptionMessage = ex is null
                                ? Resources.Strings.NoExceptionDetailsPresent
                                : ex
                                #if USE_SHUTDOWN
                                .ToString();
                                #else
                                .Message;
                                #endif

        using (new ModalGuard())
        {
            var form = Application.OpenForms.Cast<IWin32Window>().FirstOrDefault();

            var handle = IntPtr.Zero;
            try
            {
                handle = GetActiveWindow();
                if (form is not null)
                {
                    handle = form.Handle;
                }
            }
            catch
            {
                // Ignored.
            }

            var dialogResult = TaskDialogUtils.NotSupported;
            try
            {
                if (_isBatchMode)
                {
                    return;
                }

                dialogResult = TaskDialogUtils.Show(handle,
                    Resources.Strings.WindowTitle,
                    Resources.Strings.UnexpectedErrorOccured,
                    (ex?.Message ?? exceptionMessage).AppendDot(),
                    TaskDialogIcon.Error,
                    BeforeShow);

                void BeforeShow(TaskDialogPage taskDialog)
                {
                    MainForm.AddExceptionDetails(taskDialog, ex);

                    var copyAndCloseButton = new TaskDialogButton(Resources.Strings.CopyToClipboardAndClose);
                    copyAndCloseButton.Click += delegate { ClipboardUtils.CopyToClipboard((ex?.ToString() ?? exceptionMessage).HideUserName()); };

                    taskDialog.Buttons.Add(copyAndCloseButton);
                    taskDialog.Buttons.Add(TaskDialogButton.Close);
                    taskDialog.DefaultButton = TaskDialogButton.Close;
                }
            }
            catch
            {
                // Ignored.
            }

            if (dialogResult == TaskDialogUtils.NotSupported)
            {
                MessageBox.Show(form, exceptionMessage.AppendDot(), Resources.Strings.WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    [Conditional("DEBUG")]
    private static void DebugValidation()
    {
        ValidateProperties.For<Preferences>(typeof(Preferences.Properties));
        ValidateProperties.For<Options>(typeof(Options.Properties));

        Debug.Assert(Enum.GetValues(typeof(Preferences.CheckInterval)).Length == 3, "Update fields for CheckInterval enum!");
        Debug.Assert(Enum.GetValues(typeof(LanguagesSupported)).Length == 2, "Update fields for Localizations enum!");
    }
}
