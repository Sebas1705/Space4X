; Installer for Windows. Built by tools/package.py, which passes Version, Source, Out and Icon.
; It installs for the current user, so it never asks for an administrator. Saves live in %APPDATA%\Space4X and are never touched.

[Setup]
AppId={{6E1F0C52-7B0A-4B52-9C1D-5A4F3B9E8D21}
AppName=Space4X
AppVersion={#Version}
AppVerName=Space4X {#Version}
AppPublisher=Sebas1705
AppPublisherURL=https://github.com/Sebas1705/Space4X
AppSupportURL=https://github.com/Sebas1705/Space4X/issues
AppUpdatesURL=https://github.com/Sebas1705/Space4X/releases
VersionInfoVersion={#Version}
DefaultDirName={autopf}\Space4X
DefaultGroupName=Space4X
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#Out}
OutputBaseFilename=Space4X-{#Version}-windows-setup
SetupIconFile={#Icon}
UninstallDisplayIcon={app}\Space4X.exe
UninstallDisplayName=Space4X
Compression=lzma2/max
SolidCompression=yes
LZMANumBlockThreads=4
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; An update must not leave libraries of the version before
Type: filesandordirs; Name: "{app}\data_Space4X.Game_windows_x86_64"

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\Space4X"; Filename: "{app}\Space4X.exe"
Name: "{autodesktop}\Space4X"; Filename: "{app}\Space4X.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Space4X.exe"; Description: "{cm:LaunchProgram,Space4X}"; Flags: nowait postinstall skipifsilent
; An update that the game started opens it again
Filename: "{app}\Space4X.exe"; Flags: nowait; Check: Relaunch

[CustomMessages]
en.StillRunning=Space4X is still open. Close it and try again.
es.StillRunning=Space4X sigue abierto. Ciérralo y vuelve a intentarlo.

[Code]
function Relaunch: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:relaunch|0}') = '1');
end;

{ The game saves and closes by itself after starting an update: give it time. }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Tries: Integer;
begin
  Tries := 0;
  while CheckForMutexes('Space4X.Running') and (Tries < 60) do
  begin
    Sleep(500);
    Tries := Tries + 1;
    if not WizardSilent and (Tries > 4) then
      Break;
  end;
  if CheckForMutexes('Space4X.Running') then
    Result := CustomMessage('StillRunning')
  else
    Result := '';
end;
