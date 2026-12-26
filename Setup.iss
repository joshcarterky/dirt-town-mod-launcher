#define Version GetFileVersion("Pitstop.exe")
[Setup]
#ifdef SmokeTest
AppId=Pitstop.DirtTown.SmokeTest
CreateUninstallRegKey=no
AllowNoIcons=yes
#else
AppId=Pitstop.DirtTown
#endif
AppName=Pitstop for Dirt Town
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
UninstallDisplayName=Pitstop for Dirt Town
[Tasks]
Name: desktopicon; Description: "Create a &desktop shortcut"; Flags: unchecked
[Files]
Source: "Pitstop.exe"; DestDir: "{app}"
Source: "LICENSE.txt"; DestDir: "{app}\Docs"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}\Docs"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Pitstop for Dirt Town"; Filename: "{app}\Pitstop.exe"
Name: "{userdesktop}\Pitstop for Dirt Town"; Filename: "{app}\Pitstop.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\Pitstop.exe"; Description: "Open Pitstop"; Flags: nowait postinstall skipifsilent

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
#ifndef SmokeTest
  if CompareText(ExpandConstant('{app}'), ExpandConstant('{localappdata}\Programs\Pitstop')) <> 0 then
    Result := 'Install Pitstop in its own local Programs directory.';
#endif
  if FileExists(ExpandConstant('{app}\dirttown.exe')) then
    Result := 'The game folder cannot be used to install Pitstop.';
end;

