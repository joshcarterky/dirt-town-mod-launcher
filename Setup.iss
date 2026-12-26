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
Source: "LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Pitstop for Dirt Town"; Filename: "{app}\Pitstop.exe"
Name: "{userdesktop}\Pitstop for Dirt Town"; Filename: "{app}\Pitstop.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\Pitstop.exe"; Description: "Open Pitstop"; Flags: nowait postinstall skipifsilent

