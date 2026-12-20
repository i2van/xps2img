[Code]

function InitializeSetup: Boolean;
var
  errorCode: Integer;
  msgBoxResult: Integer;
begin
  Result := IsUpdate or SingleSetupInstance_InitializeSetup;
  if not Result then Exit;

  // .NET 4.5+ framework check.
  if not NETFW_IsDetectedNoSP(NETFW_Version45) then
  begin
    msgBoxResult := SuppressibleTaskDialogMsgBox(CustomMessage('Msg_DotNetTitle'),
                      CustomMessage('Msg_DotNetInstruction'),
                      mbConfirmation,
                      MB_YESNOCANCEL, [CustomMessage('Msg_DotNetYes'), CustomMessage('Msg_DotNetNo')],
                      0,
                      idNo);
    if msgBoxResult = idYes then
      ShellExec('open', NETFW_Version45Uri, '', '', SW_SHOWNORMAL, ewNoWait, errorCode);
    Result := msgBoxResult = idCancel;
  end;
end;

procedure InitializeWizard;
begin
  SingleSetupInstance_InitializeWizard;

  AddUseCurrentDirCheckBox;

  DirValues[IndexOfPortable] := ApplicationData;

  case IsAdminInstallMode of
    True:
    begin
      InstallModeCM := 'Msg_SetupModeInstall';
      DirValues[IndexOfInstall] := WizardForm.DirEdit.Text;
    end;

    False:
    begin
      InstallModeCM := 'Msg_SetupModeInstallUserOnly';
      DirValues[IndexOfInstall] := DirValues[IndexOfPortable];
    end;
  end;

  if IsUpdate then
  begin
    DirValues[IndexOfPortable] := WizardForm.DirEdit.Text;
    DirValues[IndexOfInstall]  := DirValues[IndexOfPortable];
  end;

  SetupModePage := CreateInputOptionPage(wpLicense,
    CustomMessage('Msg_SetupMode'),
    CustomMessage('Msg_SetupModeQuestion'),
    CustomMessage('Msg_SetupModeGroupTitle'),
    True, False);

  SetupModePage.Add(CustomMessage(InstallModeCM));
  SetupModePage.Add(CustomMessage('Msg_SetupModePortable'));

  SetupModePage.SelectedValueIndex := Convert_BooleanToInteger(IsPortable);
end;

procedure DeinitializeSetup;
begin
  SingleSetupInstance_DeinitializeSetup;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  case CurPageID of
    wpSelectDir:
    begin
      WizardForm.DirEdit.Text := DirValues[IsInstallableIndex];
      UseCurrentDirCheckBox.Visible := IsUserPortable;
      UpdateUseCurrentDir;
    end;

    wpSelectTasks:
    begin
      if not TaskValuesInit then
      begin
        UpdateTaskValues(True);
        TaskValuesInit := True;
      end;
      TasksList.Checked[TaskDesktopIndex]   := TaskDesktopValues[IsInstallableIndex];
      TasksList.Checked[TaskExtensionIndex] := TaskExtensionValues[IsInstallableIndex];
      TasksList.Checked[TaskFirewallIndex]  := TaskFirewallValues[IsInstallableIndex];
    end;

    wpSelectProgramGroup:
    begin
      if not NoIconsCheckValuesInit then
      begin
        NoIconsCheckValues[IndexOfPortable] := true;
        NoIconsCheckValues[IndexOfInstall]  := WizardForm.NoIconsCheck.Checked;
        GroupEditValues[IndexOfPortable]    := WizardForm.GroupEdit.Text;
        GroupEditValues[IndexOfInstall]     := WizardForm.GroupEdit.Text;
        NoIconsCheckValuesInit:= true;
      end;
      WizardForm.NoIconsCheck.Checked := NoIconsCheckValues[IsInstallableIndex];
      WizardForm.GroupEdit.Text := GroupEditValues[IsInstallableIndex];
    end;
  end;
end;

#define private FirewallProcessImageFileName  "ExpandConstant('" + AppExe + "')"

procedure CurStepChanged(CurStep: TSetupStep);
begin
  case CurStep of
    ssPostInstall:
    begin
      if WizardIsTaskSelected('{#Task_AddWFRule}') then
        WindowsFirewall_AddException('{#AppName}', {#FirewallProcessImageFileName}, '{#FirewallGroup}');
      if WizardIsTaskSelected('{#Task_RegisterExtension}') then
        MRU_Append('{#XPSFileExtension}', '{#AppExe}');
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  case CurUninstallStep of
    usPostUninstall:
    begin
      WindowsFirewall_RemoveException('{#AppName}', {#FirewallProcessImageFileName});
      MRU_Remove('{#XPSFileExtension}', '{#AppExe}');
    end;

    usUninstall:
    begin
      if DirExists(ApplicationData) and
         (
            UninstallSilent or
            (
                TaskDialogMsgBox(
                    CustomMessage('Msg_KeepSettingsTitle'),
                    CustomMessage('Msg_KeepSettingsInstruction'),
                    mbConfirmation,
                    MB_YESNO, [CustomMessage('Msg_KeepSettingsYes'), CustomMessage('Msg_KeepSettingsNo')], 0) = idNo
            )
         ) then DelTree(ApplicationData, True, True, True);
    end;
  end;
end;

#undef FirewallProcessImageFileName

function BackButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  UpdateSetupTypeData(CurPageID);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;

  if CurPageID = SetupModePage.ID then
  begin
    IsUserPortable := SetupModePage.SelectedValueIndex <> 0;
    Exit;
  end;

  UpdateSetupTypeData(CurPageID);
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
var
  S: String;
  CR: String;
  InstallMode: String;
begin
  CR := NewLine + NewLine;

  S := CustomMessage('Msg_SetupModeReadyPage') + NewLine + Space;

  case IsPortable of
    True:   InstallMode := 'Msg_SetupModePortable';
    False:  InstallMode := InstallModeCM;
  end;

  S := S + CustomMessage(InstallMode);

  StringChangeEx(S, '&', '', True);

  S := S + CR + MemoDirInfo;

  if MemoGroupInfo <> '' then S := S + CR + MemoGroupInfo;
  if MemoTasksInfo <> '' then S := S + CR + MemoTasksInfo;

  Result := S;
end;

procedure OnUseCurrentDirCheckBoxClick(Sender: TObject);
begin
  if UseCurrentDir then
  begin
    PreviousDir := WizardForm.DirEdit.Text;
    WizardForm.DirEdit.Text := ExpandConstant('{src}') + '\' + ExtractFileName(PreviousDir);
  end
  else
  begin
    WizardForm.DirEdit.Text := PreviousDir;
  end;
  UpdateUseCurrentDir;
end;

[/Code]
