#define ISM_RequiredVersion       "6.0.3"
#define ISM_RequiredUnicode

#define ISM_PortableSupport

#define ISM_CleanTranslationOnly

#ifndef AppArchitecture
    #define AppArchitecture     "x64"
#endif

#ifndef BinariesPath
    #define BinariesPath        "..\_bin\Release\publish\" + AppArchitecture + "\"
#endif

#if !Pos("release\", LowerCase(BinariesPath))
    #define DEBUG
#endif

#ifndef ISM_RootDir
    #define ISM_RootDir         AddBackslash(CompilerPath) + "Include/ISM"
#endif

#pragma include __INCLUDE__ + ";" + ISM_RootDir

#include "Include/Values.isi"
#include "Include/WinVer.isi"

#define MinVersion              Windows10_1607

#define PrivilegesRequired      none

#define AppMutex                "Xps2ImgInnoSetupGuard"

#define AppName                 "XPS to Images Converter"

#define AppNamePart             "{app}\xps2img"
#define AppExe                  AppNamePart + "UI.exe"
#define AppExeFileName          ExtractFileName(AppExe)
#define AppSettingsFile         "{code:AppSettingsFilePath}\" + ChangeFileExt(AppExeFileName, "settings")

#define AppVersion              GetFileVersion(BinariesPath + AppExeFileName)

#define AppPublisherURL         "https://github.com/i2van/xps2img"
#define AppUpdatesURL           "https://github.com/i2van/xps2img/releases"
#define AppSupportURL           "https://github.com/i2van/xps2img/issues"

#if AppArchitecture == "x86"
    #define ArchitecturesAllowed            x86compatible
#elif AppArchitecture == "x64"
    #define ArchitecturesAllowed            x64compatible
    #define ArchitecturesInstallIn64BitMode x64compatible
#elif AppArchitecture == "arm64"
    #define ArchitecturesAllowed            arm64
    #define ArchitecturesInstallIn64BitMode arm64
#else
    #error Unsupported AppArchitecture: x86, x64 or arm64 expected.
#endif

#define OutputDir               "_Output"
#define OutputBaseFilename      "Xps2ImgSetup-" + AppArchitecture + "-" + AppVersion

#define Owner                   "Ivan Ivon"

#define VersionInfoCopyright    "Copyright © 2010-" + GetDateTimeString("yyyy", "", "") + " " + Owner
#define VersionInfoCompany      AppPublisherURL
#define VersionInfoDescription  AppName + " Setup"
#define VersionInfoOriginalFileName OutputBaseFilename + ".exe"

#define AppComments             "XPS (XML Paper Specification) document to set of images conversion utility."
#define AppContact              VersionInfoCompany
#define AppPublisher            Owner + " (" + VersionInfoCompany + ")"
#define AppReadmeFile           "https://github.com/i2van/xps2img#readme"

#define Task_RegisterExtension  "registerextension"

#define ChangesAssociations     "WizardIsTaskSelected('" + Task_RegisterExtension + "')"

#define Uninstallable           "IsInstallable"
#define CreateUninstallRegKey   "IsInstallable"

#define AllowNoIcons            yes

#define SetupIconFile           "Icons/Application.ico"

#define WizardImageFile         "Images/WizardImage.bmp"
#define WizardSmallImageFile    "Images/WizardSmallImage.bmp"

#define X2IFileExtension        "x2i"
#define XPSFileExtension        "xps"
#define X2IFileDescription      AppName + " Settings"

#include "Include/Defaults.isi"

#include "Include/Extra/Code/SingleSetupInstance.isi"
#include "Include/Extra/Code/RegisterOpenWith.isi"
#include "Include/Extra/Code/CmdLine.isi"
#include "Include/Extra/Code/Convert.isi"
#include "Include/Extra/Code/MSXML.isi"

#include "Code/Params.iss"
#include "Code/Code.iss"
#include "Code/Events.iss"

#include "Include/IncludeAll.isi"

#define Common_RunFlags     RunFlag_NoWait + RunFlag_PostInstall + RunFlag_SkipIfSilent

#define ApplicationFile(name, indexing=false)  Local[0]=BinariesPath + name, FileExists(Local[0]) ? File(source=Local[0], flags=FileFlag_Defaults, attribs=(indexing ? '' : FileAttr_NotContentIndexed)) : InstallDelete("{app}\" + name)

#define PortableMarkFile    "xps2imgUI.exe.portable"

#include "Lang/en/Messages.iss"
#include "Lang/uk/Messages.iss"

#include "Code/GenCode.iss"

<Message("BeveledLabel", VersionInfoCompany)>

<ApplicationFile("xps2img.exe", true)>
<ApplicationFile("xps2imgUI.exe", true)>

#define Active_Check    "IsPortable"
    <ApplicationFile(PortableMarkFile)>
<Reset_ActiveCheck>

#define Active_Check     "ManageAppSettingsFile('" + AppSettingsFile + "')"
    <FileStub(AppSettingsFile)>
<Reset_ActiveCheck>

<UninstallDelete(AddBackslash("{app}") + PortableMarkFile)>

#define Active_Tasks    "desktopicon"
    <Task(Active_Tasks, "{cm:CreateDesktopIcon}", "{cm:AdditionalIcons}")>
    <IconRun(AddBackslash("{commondesktop}") + AppName, AppExe)>
<Reset_ActiveTasks>

#define Active_Tasks    Task_RegisterExtension
    <Task(Active_Tasks, "{cm:Task_RegisterFileAssociations}", "{cm:Task_SystemIntegrationTitle}")>

    <RegisterDocumentExtension(X2IFileExtension, X2IFileDescription)>
    <RegisterApplication()>
<Reset_ActiveTasks>

#define AppUrlGeneric(folder) Local[0]=AddBackslash(folder) + Utils_CmFormat("Menu_WebSite", AppName), Url(Local[0], Local[0], AppPublisherURL)

<AppUrlGeneric("{app}")>

#define Active_Check    "not WizardNoIcons"
    <AppUrlGeneric("{group}")>
<Reset_ActiveCheck>

#define Active_Check    "IsInstallable"
    <Icon(Const_UninstallGroup + Utils_CmFormat("UninstallProgram", AppName), "{uninstallexe}")>
<Reset_ActiveCheck>

<Icon("{group}\{cm:License}", "{app}\license.rtf")>

<IconRun(AddBackslash("{group}") + AppName, AppExe)>
<Url("{group}\{cm:Help}", "{group}\{cm:Help}", AppReadmeFile)>

<Run(filename=AppExe, flags=Utils_RemoveFlag(RunFlag_SkipIfSilent, Common_RunFlags), description=Utils_CmFormat("LaunchProgram", AppName))>
<Run(filename=AppReadmeFile, flags=Common_RunFlags + RunFlag_ShellExec + RunFlag_Unchecked, description=Utils_CmFormat("ViewHelp", AppName))>

<InstallDelete("{app}\*.url")>
<InstallDelete("{group}", DeleteFlag_FilesAndOrDirs)>

<Debug_ViewTranslation>
