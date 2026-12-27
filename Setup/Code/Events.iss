[Code]

function InitializeSetup: Boolean;
begin
  // Application exits when Setup has been started, i.e., elevation has not been cancelled.
  if IsUpdate then CreateMutex('{#UpdateMutex}');

  Result := ArchitectureCheck_InitializeSetup;
  if Result then
    Result := IsUpdate or SingleSetupInstance_InitializeSetup;
end;

procedure InitializeWizard;
begin
  SingleSetupInstance_InitializeWizard;

  Elevation_InitializeWizard;

  ArchitectureCheck_InitializeWizard;

  AddUseCurrentDirCheckBox;

  DirValues[IndexOfPortable]        := ApplicationData;
  DirValues[IndexOfInstall]         := InstallDir(True);
  DirValues[IndexOfInstallUserOnly] := InstallDir(False);

  if IsPortable and CmdLine_HasParam('dir') then DirValues[IndexOfPortable] := WizardForm.DirEdit.Text;

  if IsUpdate or IsRestarted then
  begin
    DirValues[IndexOfPortable]        := WizardForm.DirEdit.Text;
    DirValues[IndexOfInstall]         := WizardForm.DirEdit.Text;
    DirValues[IndexOfInstallUserOnly] := WizardForm.DirEdit.Text;
  end;

  // Selected by user, so the previous installation value should not be used.
  if IsRestarted then WizardForm.NoIconsCheck.Checked := CmdLine_HasParam('noicons');

  SetupModePage := CreateInputOptionPage(wpLicense,
    CustomMessage('Msg_SetupMode'),
    CustomMessage('Msg_SetupModeQuestion'),
    CustomMessage('Msg_SetupModeGroupTitle'),
    True, False);

  SetupModePage.Add(SetupModeMessage(IndexOfInstall));
  SetupModePage.Add(SetupModeMessage(IndexOfInstallUserOnly));
  SetupModePage.Add(SetupModeMessage(IndexOfPortable));

  if IsPortable then
    SetupModePage.SelectedValueIndex := 2
  else
    // Silent Setup installs for all users only if it is run with /allusers.
    SetupModePage.SelectedValueIndex := Convert_BooleanToInteger((WizardSilent or IsRestarted or IsInstalledForUserOnly) and not IsAdminInstallMode);

  UpdateSetupMode;
end;

procedure DeinitializeSetup;
begin
  SingleSetupInstance_DeinitializeSetup;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := ArchitectureCheck_ShouldSkipPage(PageID) or Elevation_ShouldSkipPage(PageID);
end;

#if !defined(DEBUG) && !defined(ISM_ExitSetupWithoutUserConfirmation)
procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  ArchitectureCheck_CancelButtonClick(CurPageID, Confirm);
end;
#endif

procedure CurPageChanged(CurPageID: Integer);
begin
  ArchitectureCheck_CurPageChanged(CurPageID);
  Elevation_CurPageChanged(CurPageID);

  case CurPageID of
    wpSelectDir:
    begin
      WizardForm.DirEdit.Text := DirValues[SetupModeIndex];
      UseCurrentDirCheckBox.Visible := IsUserPortable;
      UpdateUseCurrentDir;
    end;

    wpSelectTasks:
    begin
      if not TaskValuesInit then
      begin
        InitTaskValues(IndexOfInstall);
        InitTaskValues(IndexOfInstallUserOnly);
        TaskValuesInit := True;
      end;
      TasksList.Checked[TaskDesktopIndex]   := TaskDesktopValues[SetupModeIndex];
      TasksList.Checked[TaskExtensionIndex] := TaskExtensionValues[SetupModeIndex];
    end;

    wpSelectProgramGroup:
    begin
      if not NoIconsCheckValuesInit then
      begin
        NoIconsCheckValues[IndexOfPortable] := true;
        GroupEditValues[IndexOfPortable]    := WizardForm.GroupEdit.Text;
        InitGroupValues(IndexOfInstall);
        InitGroupValues(IndexOfInstallUserOnly);
        NoIconsCheckValuesInit:= true;
      end;
      WizardForm.NoIconsCheck.Checked := NoIconsCheckValues[SetupModeIndex];
      WizardForm.GroupEdit.Text := GroupEditValues[SetupModeIndex];
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  case CurStep of
    ssInstall:
    begin
      Elevation_BeforeInstall;

      if IsInstallable then FindObsoleteUninstaller;
    end;

    ssPostInstall:
    begin
      UpdateAppSettingsLanguage;

      if IsInstallable then
      begin
        DeleteObsoleteGroupIcons;
        DeleteObsoleteUninstaller;
      end;

      if WizardIsTaskSelected('{#Task_RegisterExtension}') then
      begin
        MRU_Append('{#XPSFileExtension}', '{#AppExe}');
        MRU_Append('{#OXPSFileExtension}', '{#AppExe}');
      end;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  case CurUninstallStep of
    usPostUninstall:
    begin
      MRU_Remove('{#XPSFileExtension}', '{#AppExe}');
      MRU_Remove('{#OXPSFileExtension}', '{#AppExe}');
    end;

    usUninstall:
    begin
      if DirExists(ApplicationData) and
         // Settings are used by the portable application.
         not FileExists(ApplicationData + '\{#PortableMarkFile}') and
         (
            UninstallSilent or
            (
                TaskDialogMsgBox(
                    CustomMessage('Msg_KeepSettingsTitle'),
                    CustomMessage('Msg_KeepSettingsInstruction'),
                    mbConfirmation,
                    MB_YESNO, [CustomMessage('Msg_KeepSettingsYes'), CustomMessage('Msg_KeepSettingsNo')], 0) = idNo
            )
         ) then DeleteAppSettings;
    end;
  end;
end;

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
    UpdateSetupMode;
    Exit;
  end;

  // Portable application keeps settings in its folder.
  if (CurPageID = wpSelectDir) and IsPortable and not (WizardSilent or IsAdmin or IsDirWritable(WizardDirValue)) then
  begin
    MsgBox(CustomMessage('Msg_PortableDirNotWritable'), mbError, MB_OK);
    Result := False;
    Exit;
  end;

  UpdateSetupTypeData(CurPageID);
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
var
  S: String;
  CR: String;
begin
  CR := NewLine + NewLine;

  S := CustomMessage('Msg_SetupModeReadyPage') + NewLine + Space;

  S := S + SetupModeMessage(SetupModeIndex);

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
