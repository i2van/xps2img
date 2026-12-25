using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

using CommandLine;

using TKageyu.Utils;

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
        Application.ThreadException += static (sender, e) =>
        {
            HandleException(e.Exception);

            // Minimized window would be left open otherwise.
            if (_isBatchMode)
            {
                Environment.Exit(ReturnCode.Failed);
            }
        };

        LocalizationManager.SetUICulture((int)LanguagesSupported.English);
        
        PropertyGridEx.ResourceManager = Resources.Strings.ResourceManager;

        LocalizableTypeDescriptionProviderInstaller.AddProvider<Preferences>(typeof(Resources.Strings));
        LocalizableTypeDescriptionProviderInstaller.AddProvider<UIOptions>(typeof(Xps2Img.Shared.Resources.Strings));

        Parser.RegisterStringsSource<Xps2Img.Shared.Resources.Strings>();

        string? invalidOptionMessage = null;

        HashSet<string> commandLineOptionNames = [];
        HashSet<string> settingsOptionNames = [];

        var options = Parser.IsUsageRequested(args) ? null : Parser.Parse<UIOptions>(args, Parser.ApplicationName, true, InvalidOptionAction, name => commandLineOptionNames.Add(name));

        var mainForm = new MainForm { Icon = GetApplicationIcon() };

        SettingsManager.DeserializeSettings(mainForm);

        if (options is not null)
        {
            CheckBatchOption(options, args, InvalidOptionAction);

            _isBatchMode = options.Batch;

            if (_isBatchMode && HasBatchInvalidOption(invalidOptionMessage))
            {
                return;
            }

            if (SettingsManager.IsSettingFile(options.SrcFile))
            {
                var settingsModel = SettingsManager.LoadSettings(options.SrcFile, InvalidOptionAction, name => settingsOptionNames.Add(name));

                if (options.Batch || settingsModel.IsBatchMode)
                {
                    ApplyBatchOptions(options, settingsModel.OptionsObject);
                }

                mainForm.Model = settingsModel;
            }
            else
            {
                mainForm.Model = new Xps2ImgModel(options);
            }

            _isBatchMode = mainForm.Model.IsBatchMode;

            if (_isBatchMode && HasBatchArgumentsError(mainForm.Model, invalidOptionMessage))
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

        Environment.ExitCode = model.PublicExitCode;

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

        // Ignored option would be replaced with the default one: batch might convert or delete wrong images.
        void InvalidOptionAction(string? propertyName, string message) =>
            invalidOptionMessage ??= propertyName is null
                                        ? message
                                        : $"{MainForm.GetOptionDisplayName(propertyName) ?? propertyName}: {message}";

        // Batch, clean and post action are never saved to the settings file, so they are taken from the command line only.
        void ApplyBatchOptions(UIOptions commandLineOptions, UIOptions settingsOptions)
        {
            settingsOptions.Clean = commandLineOptions.Clean;
            settingsOptions.PostAction = commandLineOptions.PostAction;
            settingsOptions.Batch = true;

            string[] allowedOptionNames = [nameof(Options.SrcFile), nameof(Options.Batch), nameof(Options.Clean), nameof(Options.PostAction), nameof(Options.Silent)];
            foreach (var name in commandLineOptionNames.Except(allowedOptionNames))
            {
                InvalidOptionAction(name, Resources.Strings.OptionIsNotAllowedWithSettingsFile);
            }

            string[] commandLineOnlyOptionNames = [nameof(Options.Clean), nameof(Options.PostAction)];
            foreach (var name in settingsOptionNames.Intersect(commandLineOnlyOptionNames))
            {
                InvalidOptionAction(name, Resources.Strings.OptionIsNotAllowedInSettingsFile);
            }
        }
    }

    // Icon.ExtractAssociatedIcon returns 32x32 image only.
    private static Icon GetApplicationIcon()
    {
        using var iconExtractor = new IconExtractor(Application.ExecutablePath);
        return iconExtractor.GetIcon(0);
    }

    // Batch option might be taken as a value of the preceding option if that value is missing, or be rejected if value is specified for it.
    public static void CheckBatchOption(UIOptions options, string[] args, Action<string?, string> invalidOptionAction)
    {
        string[] batchOptions = [$"-{Options.ShortOptions.Batch}", $"--{Options.Names.Batch}"];
        if (options.Batch || !args.Any(arg => batchOptions.Contains(arg) || arg.StartsWith($"--{Options.Names.Batch}=", StringComparison.Ordinal)))
        {
            return;
        }

        // Message is used only if parser has not reported invalid option already.
        invalidOptionAction(nameof(Options.Batch), Resources.Strings.BatchOptionIsUsedAsValue);
        options.Batch = true;
    }

    private static bool HasBatchInvalidOption(string? invalidOptionMessage)
    {
        if (invalidOptionMessage is null)
        {
            return false;
        }

        MainForm.WriteToParentConsole(invalidOptionMessage.AppendDot());
        Environment.ExitCode = ReturnCode.InvalidArg;
        return true;
    }

    // Nobody can fix arguments in batch mode, so exit instead of waiting for user input.
    private static bool HasBatchArgumentsError(Xps2ImgModel model, string? invalidOptionMessage)
    {
        if (HasBatchInvalidOption(invalidOptionMessage))
        {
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

        // Nobody can close message box in batch mode.
        if (_isBatchMode)
        {
            try
            {
                MainForm.WriteToParentConsole((ex?.Message ?? exceptionMessage).AppendDot());
            }
            catch
            {
                // Ignored.
            }

            return;
        }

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
