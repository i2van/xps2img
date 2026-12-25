[Code]

var
  SetupModePage: TInputOptionWizardPage;
  NoIconsCheckValues: array [0..2] of Boolean;
  GroupEditValues: array [0..2] of String;
  TaskDesktopValues: array [0..2] of Boolean;
  TaskExtensionValues: array [0..2] of Boolean;
  DirValues: array [0..2] of String;
  TaskValuesInit: Boolean;
  NoIconsCheckValuesInit: Boolean;
  UseCurrentDirCheckBox: TNewCheckBox;
  PreviousDir: String;
  ObsoleteUninstaller: String;

function ApplicationData: String;
begin
    Result := ExpandConstant(AddBackslash('{userappdata}') + '{#AppName}');
end;

function AppSettingsFilePath: String;
begin
  case IsPortable of
    True:  Result := ExpandConstant('{app}');
    False: Result := ApplicationData;
  end;
  Result := AddBackslash(Result) + '{#AppSettingsFileName}';
end;

function TasksList: TNewCheckListBox;
begin
  Result := WizardForm.TasksList;
end;

function GetTasksListIndex(message: String) : Integer;
begin
  Result := TasksList.Items.IndexOf(CustomMessage(message));
end;

function TaskDesktopIndex: Integer;
begin
  Result := GetTasksListIndex('CreateDesktopIcon');
end;

function TaskExtensionIndex: Integer;
begin
  Result := GetTasksListIndex('Task_RegisterFileAssociations');
end;

procedure UpdateTaskValues(Index: Integer);
begin
  TaskDesktopValues[Index]   := TasksList.Checked[TaskDesktopIndex];
  TaskExtensionValues[Index] := TasksList.Checked[TaskExtensionIndex];
end;

const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#AppName}_is1';

  IndexOfPortable        = 0;
  IndexOfInstall         = 1;
  IndexOfInstallUserOnly = 2;

function SetupModeIndex: Integer;
begin
  if IsPortable then
    Result := IndexOfPortable
  else if IsUserOnly then
    Result := IndexOfInstallUserOnly
  else
    Result := IndexOfInstall;
end;

function SetupModeMessage(Index: Integer): String;
begin
  case Index of
    IndexOfPortable:        Result := CustomMessage('Msg_SetupModePortable');
    IndexOfInstallUserOnly: Result := CustomMessage('Msg_SetupModeInstallUserOnly');
    IndexOfInstall:
      if IsAdmin then
        Result := CustomMessage('Msg_SetupModeInstall')
      else
        Result := CustomMessage('Msg_SetupModeInstallElevated');
  end;
end;

// Setup detects the previous installation folder for the current install mode only.
function InstallDir(AllUsers: Boolean): String;
var
  RootKey: Integer;
  ProgramFiles: String;
begin
  if AllUsers = IsAdminInstallMode then
  begin
    Result := WizardForm.DirEdit.Text;
    Exit;
  end;

  if AllUsers then
  begin
    RootKey      := HKLM;
    ProgramFiles := '{commonpf}';
  end
  else
  begin
    RootKey      := HKCU;
    ProgramFiles := '{userpf}';
  end;

  if not RegQueryStringValue(RootKey, UninstallKey, 'Inno Setup: App Path', Result) or (Result = '') then
    Result := ExpandConstant(ProgramFiles + '\{#AppName}');
end;

function IsInstalledIn(RootKey: Integer; const Dir: String): Boolean;
var
  AppPath: String;
begin
  Result := RegQueryStringValue(RootKey, UninstallKey, 'Inno Setup: App Path', AppPath) and
            SameText(RemoveBackslashUnlessRoot(AppPath), RemoveBackslashUnlessRoot(Dir));
end;

function IsInstalledForUserOnly: Boolean;
begin
  Result := RegKeyExists(HKCU, UninstallKey) and not RegKeyExists(HKLM32, UninstallKey);
  if Result and IsWin64 then
    Result := not RegKeyExists(HKLM64, UninstallKey);
end;

// Installation for all users is registered separately by 32-bit and 64-bit Setup.
function IsInstalledByOtherArchitecture(const Dir: String; var RootKey: Integer): Boolean;
begin
  Result := False;
  if not IsWin64 then Exit;

  if Is64BitInstallMode then
    RootKey := HKLM32
  else
    RootKey := HKLM64;

  Result := IsInstalledIn(RootKey, Dir);
end;

// Returns False if the values detected by Setup should be used.
function GetPreviousInstallKey(Index: Integer; var RootKey: Integer): Boolean;
begin
  if Index = IndexOfInstallUserOnly then
  begin
    RootKey := HKCU;
    Result  := IsAdminInstallMode;
    Exit;
  end;

  Result := not RegKeyExists(HKLM, UninstallKey) and IsInstalledByOtherArchitecture(DirValues[Index], RootKey);
  if Result then Exit;

  RootKey := HKLM;
  Result  := not IsAdminInstallMode;
end;

function IsPreviousTaskSelected(RootKey: Integer; const Task: String): Boolean;
var
  Tasks: String;
begin
  // Tasks are selected by default.
  Result := not RegQueryStringValue(RootKey, UninstallKey, 'Inno Setup: Deselected Tasks', Tasks) or
            (Pos(',' + Task + ',', ',' + Tasks + ',') = 0);
end;

procedure InitTaskValues(Index: Integer);
var
  RootKey: Integer;
begin
  if CmdLine_HasParam('tasks') or CmdLine_HasParam('mergetasks') or not GetPreviousInstallKey(Index, RootKey) then
  begin
    UpdateTaskValues(Index);
    Exit;
  end;

  TaskDesktopValues[Index]   := IsPreviousTaskSelected(RootKey, '{#Task_DesktopIcon}');
  TaskExtensionValues[Index] := IsPreviousTaskSelected(RootKey, '{#Task_RegisterExtension}');
end;

procedure InitGroupValues(Index: Integer);
var
  RootKey: Integer;
  Group: String;
begin
  NoIconsCheckValues[Index] := WizardForm.NoIconsCheck.Checked;
  GroupEditValues[Index]    := WizardForm.GroupEdit.Text;

  if not GetPreviousInstallKey(Index, RootKey) then Exit;

  NoIconsCheckValues[Index] := CmdLine_HasParam('noicons') or RegValueExists(RootKey, UninstallKey, 'Inno Setup: No Icons');

  if CmdLine_HasParam('group') then Exit;

  if not RegQueryStringValue(RootKey, UninstallKey, 'Inno Setup: Icon Group', Group) or (Group = '') then
    Group := '{#AppName}';
  GroupEditValues[Index] := Group;
end;

// Group might be shared with the other applications, so only the known shortcuts are deleted.
procedure DeleteGroupIcons(const Language, Help, License, WebSite, UninstallGroup, UninstallProgram: String);
var
  Group: String;
begin
  // Shortcuts have just been created.
  if not WizardNoIcons and (Language = ActiveLanguage) then Exit;

  Group := ExpandConstant('{group}') + '\';

  DeleteFile(Group + Help + '.url');
  DeleteFile(Group + License + '.lnk');
  DeleteFile(Group + WebSite + '.url');

  if DeleteFile(Group + UninstallGroup + '\' + UninstallProgram + '.lnk') then RemoveDir(Group + UninstallGroup);
end;

procedure DeleteLocalizedGroupIcons; forward;

procedure DeleteObsoleteGroupIcons;
begin
  // Empty group name is allowed if shortcuts are not created.
  if WizardGroupValue = '' then Exit;

  DeleteLocalizedGroupIcons;
  if WizardNoIcons then DeleteFile(ExpandConstant('{group}\{#AppName}.lnk'));
end;

// Setup cannot update uninstaller of the other architecture, so it creates the new one.
procedure FindObsoleteUninstaller;
var
  AppDir, Uninstaller: String;
  RootKey: Integer;
begin
  AppDir := WizardDirValue;

  if not IsAdminInstallMode then
  begin
    RootKey := HKCU;
    if not IsInstalledIn(RootKey, AppDir) then Exit;
  end
  else if not IsInstalledByOtherArchitecture(AppDir, RootKey) then Exit;

  if not RegQueryStringValue(RootKey, UninstallKey, 'UninstallString', Uninstaller) then Exit;

  Uninstaller := RemoveQuotes(Uninstaller);
  if SameText(ExtractFileDir(Uninstaller), RemoveBackslashUnlessRoot(AppDir)) then
    ObsoleteUninstaller := Uninstaller;
end;

procedure DeleteObsoleteUninstaller;
var
  RootKey: Integer;
begin
  if (ObsoleteUninstaller <> '') and not SameText(ObsoleteUninstaller, ExpandConstant('{uninstallexe}')) then
  begin
    Log('Deleting obsolete uninstaller: ' + ObsoleteUninstaller);
    DeleteFile(ObsoleteUninstaller);
    DeleteFile(ChangeFileExt(ObsoleteUninstaller, '.dat'));
    DeleteFile(ChangeFileExt(ObsoleteUninstaller, '.msg'));
  end;

  if IsAdminInstallMode and IsInstalledByOtherArchitecture(WizardDirValue, RootKey) then
    RegDeleteKeyIncludingSubkeys(RootKey, UninstallKey);
end;

// Application might be set up in the settings folder as well, so only settings are deleted.
procedure DeleteAppSettings;
begin
  DeleteFile(ApplicationData + '\{#AppSettingsFileName}');
  DelTree(ApplicationData + '\Settings', True, True, True);
  RemoveDir(ApplicationData);
end;

procedure UpdateSetupMode;
begin
  IsUserOnly     := SetupModePage.SelectedValueIndex = 1;
  IsUserPortable := SetupModePage.SelectedValueIndex = 2;

  IsSetupModeInit := True;
end;

function UseCurrentDir: Boolean;
begin
  Result := UseCurrentDirCheckBox.Visible and UseCurrentDirCheckBox.Checked;
end;
  
procedure UpdateUseCurrentDir;
begin
  WizardForm.DirEdit.Enabled := not UseCurrentDir;
  WizardForm.DirBrowseButton.Enabled := WizardForm.DirEdit.Enabled;
end;

procedure OnUseCurrentDirCheckBoxClick(Sender: TObject); forward;

procedure AddUseCurrentDirCheckBox;
begin
  UseCurrentDirCheckBox := TNewCheckBox.Create(WizardForm);
  
  UseCurrentDirCheckBox.Parent := WizardForm.SelectDirPage;
  UseCurrentDirCheckBox.Top := WizardForm.DirEdit.Top + WizardForm.DirEdit.Height + ScaleY(8);
  UseCurrentDirCheckBox.Width := WizardForm.Width;
  UseCurrentDirCheckBox.Caption := CustomMessage('Msg_InstallToCurrentDirectory');
  
  UseCurrentDirCheckBox.OnClick := @OnUseCurrentDirCheckBoxClick;
end;

procedure UpdateSetupTypeData(CurPageID: Integer);
begin
  case CurPageID of
    wpSelectDir:
      DirValues[SetupModeIndex] := WizardForm.DirEdit.Text;

    wpSelectTasks:
      UpdateTaskValues(SetupModeIndex);

    wpSelectProgramGroup:
    begin
      NoIconsCheckValues[SetupModeIndex] := WizardForm.NoIconsCheck.Checked;
      GroupEditValues[SetupModeIndex] := WizardForm.GroupEdit.Text;
    end;
  end;
end;

const
  ApplicationLanguageXPath = '//Settings/Preferences/ApplicationLanguage';
  DefaultAppLanguageName   = 'English';
  AppSettingsFileTemplate  = '<?xml version="1.0"?>' + #13#10 +
'<Settings xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">' + #13#10 +
'  <PropertySort>Categorized</PropertySort>' + #13#10 +
'  <Preferences>' + #13#10 +
'    <ApplicationLanguage>%s</ApplicationLanguage>' + #13#10 +
'  </Preferences>' + #13#10 +
'</Settings>';

function AppLanguageName : String; forward;

procedure UpdateAppSettingsLanguage;
var
  fileName, text: String;
  xmlDoc, node: Variant;
begin
  fileName := AppSettingsFilePath;
  
  if not FileExists(fileName) then
  begin
    ForceDirectories(ExtractFileDir(fileName));
    SaveStringToFile(fileName, Format(AppSettingsFileTemplate, [ AppLanguageName ]), False);
    Exit;
  end;
  
  try
    xmlDoc := MSXML_Open(fileName); 
   
    node := MSXML_GetSingleNode(xmlDoc, ApplicationLanguageXPath);
    text := node.text;
    
    if text = '' then text := DefaultAppLanguageName;
    
    if text <> AppLanguageName then
    begin
      node.text := AppLanguageName;
      MSXML_SaveWithIndent(xmlDoc, fileName);
    end;
  except
  end
end;

[/Code]
