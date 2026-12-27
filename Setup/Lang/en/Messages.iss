; See Xps2ImgUI\Settings\Preferences.Localizations.cs for ActiveLanguageName

#define protected ActiveLanguage                        "en"
#define protected ActiveLanguageName                    "English"
#define protected MessagesFile                          "compiler:Default.isl"

#define protected Help                                  AppName + " Help"
#define protected HelpUrl                               "https://github.com/i2van/xps2img#readme"
#define protected License                               AppName + " License"
#define protected ViewHelp                              "View " + AppName + " Help"
#define protected Menu_WebSite                          "%1 Website"

; See UninstallAppTitle and UninstallProgram in MessagesFile
#define protected UninstallGroup                        "Uninstall"
#define protected UninstallProgram                      "Uninstall " + AppName

#define protected Task_RegisterFileAssociations         "&Register file associations"
#define protected Task_SystemIntegrationTitle           "System integration:"

#define protected Msg_InstallToCurrentDirectory         "Install into the &current folder"

#define protected Msg_KeepSettingsTitle                 "Application settings are about to be deleted."
#define protected Msg_KeepSettingsInstruction           "Would you like to keep the application settings?"
#define protected Msg_KeepSettingsYes                   "Yes, keep application settings"
#define protected Msg_KeepSettingsNo                    "No, delete application settings"

#define protected Msg_SetupMode                         "Set Up As"
#define protected Msg_SetupModeReadyPage                "Set up as:"
#define protected Msg_SetupModeQuestion                 "Would you like to install the application or set it up as a portable one?"
#define protected Msg_SetupModeGroupTitle               "Please specify the setup mode:"
#define protected Msg_SetupModeInstall                  "&Standard installation"
#define protected Msg_SetupModeInstallElevated          "&Standard installation (requires administrator rights)"
#define protected Msg_SetupModeInstallUserOnly          "&Install for me only"
#define protected Msg_SetupModePortable                 "P&ortable"

#define protected Msg_ElevationRequired                 "Administrator rights are required to continue the installation."
#define protected Msg_PortableDirNotWritable            "This folder is write-protected. The portable application saves its settings there, so please select another folder."

#include "../Messages.iss"
