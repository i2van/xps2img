#define private LicenseFileLocalized    "Docs\" + ActiveLanguage + "\license.rtf"

#ifndef LanguageSelector
  #define public LanguageSelector
#endif

#define public LanguageSelector LanguageSelector + "    '" + ActiveLanguage + "': Result := '" + ActiveLanguageName + "';" + NewLine

<Language(ActiveLanguage, MessagesFile, LicenseFileLocalized)>

<LocalizedCustomMessage(ActiveLanguage, "Help",               Help)>
<LocalizedCustomMessage(ActiveLanguage, "License",            License)>
<LocalizedCustomMessage(ActiveLanguage, "ViewHelp",           ViewHelp)>
<LocalizedCustomMessage(ActiveLanguage, "Menu_WebSite",       Menu_WebSite)>

<LocalizedCustomMessage(ActiveLanguage, "Task_RegisterFileAssociations",      Task_RegisterFileAssociations)>
<LocalizedCustomMessage(ActiveLanguage, "Task_AddWindowsFirewallException",   Task_AddWindowsFirewallException)>
<LocalizedCustomMessage(ActiveLanguage, "Task_SystemIntegrationTitle",        Task_SystemIntegrationTitle)>

<LocalizedCustomMessage(ActiveLanguage, "Msg_InstallToCurrentDirectory",      Msg_InstallToCurrentDirectory)>

; .NET check.
<LocalizedCustomMessage(ActiveLanguage, "Msg_DotNetTitle",       Msg_DotNetTitle)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_DotNetInstruction", Msg_DotNetInstruction)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_DotNetYes",         Msg_DotNetYes)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_DotNetNo",          Msg_DotNetNo)>

<LocalizedCustomMessage(ActiveLanguage, "Msg_KeepSettingsTitle",        Msg_KeepSettingsTitle)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_KeepSettingsInstruction",  Msg_KeepSettingsInstruction)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_KeepSettingsYes",          Msg_KeepSettingsYes)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_KeepSettingsNo",           Msg_KeepSettingsNo)>

; Setup mode.
<LocalizedCustomMessage(ActiveLanguage, "Msg_SetupMode",                   Msg_SetupMode)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_SetupModeReadyPage",          Msg_SetupModeReadyPage)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_SetupModeQuestion",           Msg_SetupModeQuestion)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_SetupModeGroupTitle",         Msg_SetupModeGroupTitle)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_SetupModeInstall",            Msg_SetupModeInstall)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_SetupModeInstallUserOnly",    Msg_SetupModeInstallUserOnly)>
<LocalizedCustomMessage(ActiveLanguage, "Msg_SetupModePortable",           Msg_SetupModePortable)>

#define Active_Languages ActiveLanguage
    <File(LicenseFileLocalized)>
<Reset_ActiveLanguages>
