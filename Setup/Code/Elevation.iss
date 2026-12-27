[Code]

// Elevation support: Setup is run without administrator rights and restarts itself from the wizard
//   - as administrator if standard installation is selected or the destination folder requires it.
//   - in the current user mode if it is run with /allusers but should install for the current user only.
// Setup elevates itself if it is run with /allusers, so the application is launched as the original user.

function IsWindowVisible(hWnd: THandle): Boolean;
external 'IsWindowVisible@User32.dll stdcall';

function IsRestarted : Boolean;
begin
  Result := CmdLine_HasParam('restarted');
end;

function IsDirWritable(const Dir: String) : Boolean;
var
  ExistingDir, TestName: String;
begin
  ExistingDir := RemoveBackslashUnlessRoot(Dir);
  while not DirExists(ExistingDir) and (ExtractFileDir(ExistingDir) <> ExistingDir) do
    ExistingDir := ExtractFileDir(ExistingDir);

  TestName := GenerateUniqueName(ExistingDir, '.tmp');

  // Folder might be allowed to be created where file is not, e.g., in the drive root.
  if DirExists(Dir) then
    Result := SaveStringToFile(TestName, '', False) and DeleteFile(TestName)
  else
    Result := CreateDir(TestName) and RemoveDir(TestName);
end;

// Wizard might be started with parameters as well, but user has changed them maybe.
function GetRestartParams : String;
begin
  Result := '/restarted=' + IntToStr(WizardForm.Handle) + ' /lang=' + ExpandConstant('{language}') +
            ' /left=' + IntToStr(WizardForm.Left) + ' /top=' + IntToStr(WizardForm.Top) +
            ' "/dir=' + WizardDirValue + '"' +
            ' "/tasks=' + WizardSelectedTasks(False) + '"';

  // Group name is not validated by the wizard if it is not used.
  if WizardNoIcons then
    Result := Result + ' /noicons'
  else
    Result := Result + ' "/group=' + WizardGroupValue + '"';

  if CmdLine_HasParam('log') then Result := Result + ' /log';
end;

// Setup which is waiting for the restarted one is hidden.
procedure Elevation_InitializeWizard;
var
  WaitingWnd: THandle;
begin
  WaitingWnd := StrToIntDef(CmdLine_GetParam('restarted'), 0);
  if (WaitingWnd <> 0) and IsWindow(WaitingWnd) then ShowWindow(WaitingWnd, SW_HIDE);
end;

const
  SETUP_CANCELLED = 2;
  ERROR_CANCELLED = 1223;

// Setup is allowed to execute itself since installation has started.
procedure Elevation_BeforeInstall;
var
  Params: String;
  ErrorCode: Integer;
begin
  // Silent Setup is expected to be run with the rights required since its exit code is the installation result.
  if IsRestarted or WizardSilent then Exit;

  // Folder is writable, see NextButtonClick.
  if IsPortable then Exit;

  Params := GetRestartParams;

  if IsAdminInstallMode then
  begin
    if not IsUserOnly then Exit;
    Params := Params + ' /currentuser';
  end
  else
  begin
    if IsUserOnly and (IsAdmin or IsDirWritable(WizardDirValue)) then Exit;
    Params := Params + ' /allusers';
  end;

  Log('Restarting: ' + Params);

  repeat
    if ShellExec('open', ExpandConstant('{srcexe}'), Params, '', SW_SHOWNORMAL, ewWaitUntilTerminated, ErrorCode) then
    begin
      // Window is still visible if elevation has been cancelled.
      if (ErrorCode <> SETUP_CANCELLED) or not IsWindowVisible(WizardForm.Handle) then Break;
      ErrorCode := ERROR_CANCELLED;
    end;
    Log('Restart failed: ' + SysErrorMessage(ErrorCode));
  until MsgBox(CustomMessage('Msg_ElevationRequired') + #13#10#13#10 + SysErrorMessage(ErrorCode), mbError, MB_RETRYCANCEL) <> IDRETRY;

  Abort;
end;

// Restarted Setup continues with the installation.
function Elevation_ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := IsRestarted and (PageID <> wpFinished);
end;

const
  BM_CLICK = $00F5;

// Ready page is shown even if it should be skipped since there are no other pages before the installation.
// Click is posted since it is ignored until the wizard is visible.
procedure Elevation_CurPageChanged(CurPageID: Integer);
begin
  // Restarted Setup is shown where the waiting one was. Wizard is centered after InitializeWizard and is not visible yet.
  if IsRestarted and (CurPageID = wpWelcome) then
  begin
    WizardForm.Left := StrToIntDef(CmdLine_GetParam('left'), WizardForm.Left);
    WizardForm.Top := StrToIntDef(CmdLine_GetParam('top'), WizardForm.Top);
  end;

  if IsRestarted and not WizardSilent and (CurPageID = wpReady) then
    PostMessage(WizardForm.NextButton.Handle, BM_CLICK, 0, 0);
end;

[/Code]
