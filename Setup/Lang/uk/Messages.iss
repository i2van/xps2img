; See Xps2ImgUI\Settings\Preferences.Localizations.cs for ActiveLanguageName

#define protected ActiveLanguage                        "uk"
#define protected ActiveLanguageName                    "Ukrainian"
#define protected MessagesFile                          "compiler:Languages\Ukrainian.isl"

#define protected Help                                  "Довідка " + AppName
#define protected HelpUrl                               "https://github.com/i2van/xps2img/blob/main/README.uk.md"
#define protected License                               "Ліцензія " + AppName + " (англійською)"
#define protected ViewHelp                              "Показати довідку " + AppName
#define protected Menu_WebSite                          "%1 в Інтернеті"

; See UninstallAppTitle and UninstallProgram in MessagesFile
#define protected UninstallGroup                        "Видалення"
#define protected UninstallProgram                      "Видалити " + AppName

#define protected Task_RegisterFileAssociations         "Р&еєструвати файлові асоціації"
#define protected Task_SystemIntegrationTitle           "Системна інтеграція:"

#define protected Msg_InstallToCurrentDirectory         "Встановити у &поточну папку"

#define protected Msg_KeepSettingsTitle                 "Налаштування програми буде видалено."
#define protected Msg_KeepSettingsInstruction           "Чи ви бажаєте залишити налаштування програми?"
#define protected Msg_KeepSettingsYes                   "Так, залишити налаштування"
#define protected Msg_KeepSettingsNo                    "Ні, видалити налаштування"

#define protected Msg_SetupMode                         "Режим встановлення"
#define protected Msg_SetupModeReadyPage                "Режим встановлення:"
#define protected Msg_SetupModeQuestion                 "Бажаєте встановити програму звичайним способом чи як портативну?"
#define protected Msg_SetupModeGroupTitle               "Оберіть режим встановлення:"
#define protected Msg_SetupModeInstall                  "&Звичайне встановлення"
#define protected Msg_SetupModeInstallElevated          "&Звичайне встановлення (потрібні права адміністратора)"
#define protected Msg_SetupModeInstallUserOnly          "Тільки для &мене"
#define protected Msg_SetupModePortable                 "&Портативна програма"

#define protected Msg_ElevationRequired                 "Для продовження встановлення потрібні права адміністратора."
#define protected Msg_PortableDirNotWritable            "Ця папка захищена від запису. Портативна програма зберігає в ній свої налаштування, тому виберіть іншу папку."

#include "../Messages.iss"

; Help link names of the previous versions.
<InstallDelete("{group}\" + AppName + " Довідка (Англійською).url")>
<InstallDelete("{group}\Довідка " + AppName + " (англійською).url")>

<LocalizedCustomMessage(ActiveLanguage, "ArchitectureCheck_Caption",                  "Архітектура програми встановлення")>
<LocalizedCustomMessage(ActiveLanguage, "ArchitectureCheck_DescriptionCompatible",    "Для цього комп’ютера рекомендовано іншу програму встановлення.")>
<LocalizedCustomMessage(ActiveLanguage, "ArchitectureCheck_DescriptionIncompatible",  "Цю програму встановлення неможливо запустити на цьому комп’ютері.")>
<LocalizedCustomMessage(ActiveLanguage, "ArchitectureCheck_Message",                  "Ця програма встановлення призначена для Windows %1, але на цьому комп’ютері встановлено Windows %2.")>
<LocalizedCustomMessage(ActiveLanguage, "ArchitectureCheck_Download",                 "Завантажте та запустіть %1:")>
<LocalizedCustomMessage(ActiveLanguage, "ArchitectureCheck_Continue",                 "Щоб усе ж встановити версію %1, натисніть «Далі».")>
<LocalizedCustomMessage(ActiveLanguage, "ArchitectureCheck_SetupName",                "програму встановлення %1")>
