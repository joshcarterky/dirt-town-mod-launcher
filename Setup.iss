#define Version GetFileVersion("Pitstop.exe")
[Setup]
#ifdef SmokeTest
AppId=Pitstop.DirtTown.SmokeTest
CreateUninstallRegKey=no
AllowNoIcons=yes
#else
AppId=Pitstop.DirtTown
#endif
AppName=Dirt Town Mod Launcher
AppVersion={#Version}
VersionInfoVersion={#Version}
DefaultDirName={localappdata}\Programs\Pitstop
DisableDirPage=yes
UsePreviousAppDir=no
UninstallFilesDir={app}\Uninstall
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0
SetupIconFile=pit.ico
UninstallDisplayIcon={app}\Pitstop.exe
OutputDir=dist
#ifdef SmokeTest
OutputBaseFilename=Setup-Test
#else
OutputBaseFilename=Pitstop-Setup-x64
#endif
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
DisableProgramGroupPage=yes
#ifndef SmokeTest
AppMutex=Local\Pitstop.DirtTown
#endif
CloseApplications=no
UninstallDisplayName=Dirt Town Mod Launcher
[Tasks]
Name: desktopicon; Description: "Create a &desktop shortcut"; Flags: unchecked
[Files]
Source: "Pitstop.exe"; DestDir: "{app}"
Source: "LICENSE.txt"; DestDir: "{app}\Docs"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}\Docs"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Dirt Town Mod Launcher"; Filename: "{app}\Pitstop.exe"
Name: "{userdesktop}\Dirt Town Mod Launcher"; Filename: "{app}\Pitstop.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\Pitstop.exe"; Description: "Open Dirt Town Mod Launcher"; Flags: nowait postinstall skipifsilent
#ifdef SmokeTest
Filename: "{cmd}"; WorkingDir: "{app}\Docs"; Parameters: "/D /C echo updated>restart-check.txt"; Flags: runhidden waituntilterminated skipifnotsilent; Check: IsLauncherUpdate
#else
Filename: "{app}\Pitstop.exe"; Parameters: "--updated"; Flags: nowait skipifnotsilent; Check: IsLauncherUpdate
#endif

[Code]
function IsLauncherUpdate(): Boolean;
begin
  Result := ExpandConstant('{param:PITSTOPUPDATE|0}') = '1';
end;

#ifndef SmokeTest
function InitializeSetup(): Boolean;
var
  Attempt: Integer;
begin
  Result := True;
  if IsLauncherUpdate() then
    for Attempt := 1 to 100 do begin
      if not CheckForMutexes('Local\Pitstop.DirtTown') then
        Break;
      Sleep(100);
    end;
end;
#endif

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
#ifndef SmokeTest
  if CompareText(ExpandConstant('{app}'), ExpandConstant('{localappdata}\Programs\Pitstop')) <> 0 then
    Result := 'Install Dirt Town Mod Launcher in its own local Programs directory.';
#endif
  if FileExists(ExpandConstant('{app}\dirttown.exe')) then
    Result := 'The game folder cannot be used to install the launcher.';
end;

