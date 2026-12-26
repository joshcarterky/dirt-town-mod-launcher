PITSTOP 1.1.0   /   Unofficial Dirt Town mod launcher
Windows x64 • .NET Framework 4.8 • Unsigned installer and portable executable

Run Pitstop-Setup-x64.exe for a per-user installation and Start menu shortcut.
Alternatively extract the portable ZIP outside the game and open Pitstop.exe.
Windows may warn about unsigned applications. Use only a trusted release.
Uninstall through Windows Installed apps. Profiles, backups and mods stay in place.

UPDATES
Settings > Check for updates checks the latest public GitHub release.
Check on startup is optional and off by default. Downloads need confirmation.
Pitstop compares the installer size and SHA-256 with the release metadata.
This checks file integrity and relies on the GitHub repository being trusted.
The installer opens after Pitstop exits. Portable copies stay in place.
Until a public release is available, distribute new installers manually.

FIRST RUN
1. Check the game and player folders in Settings. The default is the most recently
   modified numeric player folder if you have several. F5 rescans the library.
2. Close Dirt Town. In Backups, select Back up now before changing mods.
3. To play with the standard limit, leave Big Crew uninstalled. For experimental
   eight-player sessions, choose Install Big Crew in Garage and confirm the folder.
   Everyone needs the same game and mod. Never combine player-limit mods.
4. Select Play Dirt Town. At the main menu choose Check session. ACTIVE verifies
   Big Crew for this process. It cannot guarantee network stability. Compare
   codes with the group and check in-game content switches separately.
5. To remove Big Crew, close the game and select Remove. This also applies to
   recognized copies previously installed by the original installer. Unknown
   DLLs are preserved. The launcher does not automatically undo changes on exit.

CONTENT
Import mod accepts an extracted trusted content folder selected via mod.toml.
It copies the entire folder, including subfolders, to Pitstop-disabled under the
selected player. Do not select a whole project with unrelated files. Scripts can
run in the game. Import screening is limited and cannot establish trust.
Deploy moves a parked folder to mods. Park moves it back. These moves persist.
Existing local mods can be parked too. Workshop and remote content stay in place.
Use the game's Mods page to verify activation. Review Issues before launching.

PROFILES
Save current records the current Big Crew choice and all deployed local folders.
Applying a profile parks other local mods. Copy a saved profile to share it.
Paste profile applies matching local versions after confirmation. Copy mod list
is a separate inventory for friends and includes Workshop URLs. It cannot be
pasted as a profile. No save files or mod binaries are sent by Pitstop.

BACKUPS AND RECOVERY
Archives contain the saves folder contents only. Automatic backups are optional.
Close the game and preserve a separate copy of current saves before restoring.
Open backups, open the desired ZIP and extract its contents into Open saves.
Archives are kept until manually removed. Monitor free space.
Settings, profiles and backups live under %LOCALAPPDATA%\Pitstop.
Big Crew logs live under %LOCALAPPDATA%\Big Crew and may include local paths.
Player files live under %APPDATA%\Dirt Town\<player number>.
If you retire the launcher, remove Big Crew and deploy any parked mods you want
available first. Deleting the EXE leaves game changes and backups in place.

BUILD
Source is in the Pitstop workspace folder. Use Windows with the .NET SDK 10,
.NET Framework 4.8 targeting pack and PowerShell. Run .\build.ps1 there.
Tests.exe --test requires the supported Steam install. It produces previews
and test.log. The release executable excludes the test harness.
Big Crew by aprismx is included under the MIT license. See LICENSE.txt.
