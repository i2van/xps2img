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

; Setup restarts itself with /allusers if administrator rights are required, see Code/Elevation.iss
#define PrivilegesRequired      lowest
#define PrivilegesRequiredOverridesAllowed  commandline

#define AppMutex                "Xps2ImgInnoSetupGuard"
; See Xps2ImgUI\Utils\UpdateManager.cs
#define UpdateMutex             "Xps2ImgSetupUpdateStarted"

#define AppName                 "XPS to Images Converter"

#define AppNamePart             "{app}\xps2img"
#define AppExe                  AppNamePart + "UI.exe"
#define AppExeFileName          ExtractFileName(AppExe)
#define AppSettingsFileName     ChangeFileExt(AppExeFileName, "settings")
#define PortableMarkFile        AppExeFileName + ".portable"

#define AppFileVersion          GetFileVersion(BinariesPath + AppExeFileName)
#define AppVersion              Copy(AppFileVersion, 1, RPos(".", AppFileVersion) - 1)

#define AppPublisherURL         "https://github.com/i2van/xps2img"
#define AppUpdatesURL           "https://github.com/i2van/xps2img/releases"
#define AppSupportURL           "https://github.com/i2van/xps2img/issues"

#define SetupName               "Xps2ImgSetup"

#define OutputDir               "_Output"
#define OutputBaseFilename      SetupName + "-" + AppArchitecture + "-" + AppVersion

; Defines ArchitecturesInstallIn64BitMode.
#define ArchitectureCheck_Architecture  AppArchitecture
#define ArchitectureCheck_SetupFileName SetupName + "-%1-" + AppVersion + ".exe"
#define ArchitectureCheck_DownloadURL   AppUpdatesURL + "/tag/" + AppVersion

#define FooterLink_URL          AppPublisherURL

#define Owner                   "Ivan Ivon"

#define VersionInfoCopyright    "Copyright © 2010-2020, 2026-" + GetDateTimeString("yyyy", "", "") + " " + Owner
#define VersionInfoCompany      AppPublisherURL
#define VersionInfoDescription  AppName + " Setup"
#define VersionInfoOriginalFileName OutputBaseFilename + ".exe"

#define AppComments             "Utility for converting XPS (XML Paper Specification) documents to sets of images."
#define AppContact              VersionInfoCompany
#define AppPublisher            Owner + " (" + VersionInfoCompany + ")"
#define AppReadmeFile           "{cm:HelpUrl}"

#define Task_DesktopIcon        "desktopicon"
#define Task_RegisterExtension  "registerextension"

#define ChangesAssociations     "WizardIsTaskSelected('" + Task_RegisterExtension + "')"

#define Uninstallable           "IsInstallable"
#define CreateUninstallRegKey   "IsInstallable"

#define AllowNoIcons            yes

; Kilobytes. Both executables bundle the same runtime, it is stored once if the dictionary is larger than the first of them (up to 167 MB).
#define LZMADictionarySize      192 * 1024

#define SetupIconFile           "../Xps2ImgUI/Resources/Ico/Application.ico"

; Follows the Windows app mode.
#define WizardStyle             "classic dynamic"

#define WizardImageFile         "Images/WizardImage.png"
#define WizardSmallImageFile    "Images/WizardSmallImage.png"

#define X2IFileExtension        "x2i"
#define XPSFileExtension        "xps"
#define OXPSFileExtension       "oxps"
#define X2IFileDescription      AppName + " Settings"

#include "Include/Defaults.isi"

#include "Include/Extra/Code/SingleSetupInstance.isi"
#include "Include/Extra/Code/RegisterOpenWith.isi"
#include "Include/Extra/Code/CmdLine.isi"
#include "Include/Extra/Code/Convert.isi"
#include "Include/Extra/Code/MSXML.isi"
#include "Include/Extra/Code/ArchitectureCheck.isi"
#include "Include/Extra/Code/FooterLink.isi"

#include "Code/Params.iss"
#include "Code/Elevation.iss"
#include "Code/Code.iss"
#include "Code/Events.iss"

#include "Include/IncludeAll.isi"

#define Common_RunFlags     RunFlag_NoWait + RunFlag_PostInstall + RunFlag_SkipIfSilent

#define ApplicationFile(name, indexing=false)  Local[0]=BinariesPath + name, FileExists(Local[0]) ? File(source=Local[0], flags=FileFlag_Defaults, attribs=(indexing ? '' : FileAttr_NotContentIndexed)) : InstallDelete("{app}\" + name)

#include "Lang/en/Messages.iss"
#include "Lang/uk/Messages.iss"

#include "Code/GenCode.iss"

<ApplicationFile("xps2img.exe", true)>
<ApplicationFile("xps2imgUI.exe", true)>

; Shared by both executables, see KeepMixedModeAssembliesOutOfBundle in Directory.Build.targets.
; Workaround for https://github.com/i2van/xps2img/issues/4
; Keep the lines when it is fixed: files which are not published anymore are deleted on update.
<ApplicationFile("DirectWriteForwarder.dll")>
<ApplicationFile("ijwhost.dll")>
<ApplicationFile("vcruntime140_cor3.dll")>

#define Active_Check    "IsPortable"
    <ApplicationFile(PortableMarkFile)>
<Reset_ActiveCheck>

; Application is portable while the file exists.
#define Active_Check    "IsInstallable"
    <InstallDelete(AddBackslash("{app}") + PortableMarkFile)>
    <RegAppPaths(AppExeFileName)>
<Reset_ActiveCheck>

<UninstallDelete(AddBackslash("{app}") + PortableMarkFile)>
; Folder created by Setup of the other architecture is not deleted otherwise.
<UninstallDelete("{app}", DeleteFlag_DirIfEmpty)>

#define Active_Tasks    Task_DesktopIcon
    <Task(Active_Tasks, "{cm:CreateDesktopIcon}", "{cm:AdditionalIcons}")>
    <IconRun(AddBackslash("{autodesktop}") + AppName, AppExe)>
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
    <Url("{group}\{cm:Help}", "{group}\{cm:Help}", AppReadmeFile)>
<Reset_ActiveCheck>

#define Active_Check    "IsInstallable"
    <Icon(Const_UninstallGroup + Utils_CmFormat("UninstallProgram", AppName), "{uninstallexe}")>
<Reset_ActiveCheck>

<Icon("{group}\{cm:License}", "{app}\license.rtf")>

<IconRun(AddBackslash("{group}") + AppName, AppExe)>

<Run(filename=AppExe, flags=Utils_RemoveFlag(RunFlag_SkipIfSilent, Common_RunFlags), description=Utils_CmFormat("LaunchProgram", AppName))>
<Run(filename=AppReadmeFile, flags=Common_RunFlags + RunFlag_ShellExec + RunFlag_Unchecked, description=Utils_CmFormat("ViewHelp", AppName))>

<Debug_ViewTranslation>
