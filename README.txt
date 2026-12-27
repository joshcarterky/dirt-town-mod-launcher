Dirt Town Mod Launcher 1.3.2
Windows x64 • .NET Framework 4.8 • Unsigned installer and portable executable

Run Pitstop-Setup-x64.exe for a per-user installation and Start menu shortcut.
Alternatively extract the portable ZIP outside the game and open Pitstop.exe.
Windows may warn about unsigned applications. Use only a trusted release.
Uninstall through Windows Installed apps. Profiles, backups and mods stay in place.

UPDATES
Settings > Check for updates checks the latest public GitHub release.
https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest
Setup retains the Pitstop filenames and existing Windows settings folders.
Check on startup is optional and off by default. Downloads need confirmation.
Dirt Town Mod Launcher compares the installer size and SHA-256 with the release metadata.
This checks file integrity and relies on the GitHub repository being trusted.
The installer opens after Dirt Town Mod Launcher exits. Portable copies stay in place.

FIRST RUN
1. Check the game and player folders in Settings. The default is the most recently
   modified numeric player folder if you have several. F5 rescans the library.
2. Close Dirt Town. In Backups, select Back up now before changing mods.
3. Enable Big Crew or select local content in Library. Selections and profile
   changes are saved without placing any mods in the Steam installation.
4. Leave Steam running and press Play Dirt Town. The standard path uses Steam.
   Big Crew uses a private copy built from Steam build 27535554 at first Play.
   Allow roughly 332 MiB for this cache. The same player saves are used.
5. At the main menu use Check session to verify Big Crew. ACTIVE requires a
   matching live signal. Steam may redirect launches to the original game.
   If activation fails, exit the game. Dirt Town Mod Launcher never falls back to modifying
   the original. Never combine player-limit mods. Match builds with your crew.

SESSION STORAGE
A fresh install puts Pitstop.exe at %LOCALAPPDATA%\Programs\Pitstop with Docs
and Uninstall subfolders. User settings and data are separate in
%LOCALAPPDATA%\Pitstop under Backups, Cache, Packs, Profiles, Sessions and
Updates as needed. Cache is local game data. Do not redistribute it.
With Dirt Town Mod Launcher and the game closed, the Cache folder can be removed to reclaim
space. It is rebuilt next time you play with Big Crew.

Play temporarily moves only selected, parked mod folders into the player's
AppData mods directory using session-specific names. Closing Dirt Town Mod Launcher during
a modded session minimizes it for cleanup. Wait for the game to exit and
Dirt Town Mod Launcher to finish before launching elsewhere. After a forced shutdown, reopen
Dirt Town Mod Launcher with the game closed and the same player selected to recover.
Game saves, settings and Workshop subscriptions remain shared with Steam play.

UPGRADING FROM 1.2 OR EARLIER
Dirt Town Mod Launcher leaves previously installed DLLs and previously deployed local mods
alone. Existing player mods appear as Game and are controlled in Dirt Town.
Use the original installer to remove an old Big Crew install if needed.
Re-import former local content after moving the original out of the game's
mods folder yourself. Re-save any profiles that refer to old folder names.

CONTENT
Download a trusted content mod manually from Nexus Mods or another source.
Close Dirt Town. Drop a ZIP, folder or mod.toml onto the launcher, or select
Library > Import mod. Extract RAR and 7z first. Select the mod.toml file in
the extracted folder. Native DLL plugins and third-party installers require
their own setup. ZIPs can contain multiple separate mod folders. Review the
preview and confirm. A duplicate mod ID blocks the whole import.
It copies the entire folder, including subfolders, to Pitstop-disabled under the
selected player. Do not select a whole project with unrelated files. Scripts can
run in the game. Import screening is limited and cannot establish trust.
Enable queues a mod for Play. Disable removes it from the next launch.
Existing local, Workshop and remote content stay in place.
Use the game's Mods page to verify activation. Review Issues before launching.

PACKS
Packs > Build pack creates a ZIP from selected parked or deployed local mods.
Packs > Add ZIP saves a new copy of existing mod folders for review and sharing.
Content outside the mod folders is omitted. Keep required licenses with each
mod. Only redistribute content you own or have permission to share. Archives
are stored in %LOCALAPPDATA%\Pitstop\Packs. The limits are 100 mods, 12,000
entries and 1 GiB expanded. Hidden files and nested archives are unsupported.
Packs > Import places the included mods in Parked. Enable each one as needed.
Browse packs lists public GitHub issues tagged in the title with [Mod Pack].
Upload > Start post opens a draft. Sign in on GitHub, attach a ZIP up to
25 MB or paste a larger pack's download link, edit the credits and submit.
Upload ZIP requires GitHub CLI installed in Program Files and gh auth login.
After confirmation it creates a public pitstop-packs repository on your
account if needed, uploads the selected ZIP as a release and copies the link.
You may then post the link to the Dirt Town Mod Launcher community. Review the whole ZIP
for private files before uploading. No game or launcher credentials are needed.

PROFILES
Save current records the current Big Crew choice and the selected mod folders.
Applying a profile updates the next launch. Copy a saved profile to share it.
Paste profile applies matching local versions after confirmation. Copy mod list
is a separate inventory for friends and includes Workshop URLs. It cannot be
pasted as a profile. Copying a profile shares no game files.

BACKUPS AND RECOVERY
Archives contain the saves folder contents only. Automatic backups are optional.
Close the game and preserve a separate copy of current saves before restoring.
Open backups, open the desired ZIP and extract its contents into Open saves.
Archives are kept until manually removed. Monitor free space.
Settings, profiles and backups live under %LOCALAPPDATA%\Pitstop.
Big Crew logs live under %LOCALAPPDATA%\Big Crew and may include local paths.
Player files live under %APPDATA%\Dirt Town\<player number>.
Wait for cleanup before uninstalling. Backups and parked mods are preserved.

BUILD
Source is in the Pitstop workspace folder. Use Windows with the .NET SDK 10,
.NET Framework 4.8 targeting pack and PowerShell. Run .\build.ps1 there.
Tests.exe --test requires the supported Steam install. It produces previews
and test.log. The release executable excludes the test harness.
Big Crew by aprismx is included under the MIT license. See LICENSE.txt.
