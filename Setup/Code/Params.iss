[Code]

// Update support.

function IsUpdate : Boolean;
begin
    Result := CmdLine_HasParam('update');
end;

var
  IsUserPortable: Boolean;
  IsUserOnly: Boolean;
  IsSetupModeInit: Boolean;

// Mode selected in the wizard takes precedence over the command line.
function IsPortable : Boolean;
begin
    if IsSetupModeInit then
      Result := IsUserPortable
    else
      Result := CmdLine_HasParam('portable');
end;

function IsInstallable : Boolean;
begin
    Result := not IsPortable;
end;

[/Code]
