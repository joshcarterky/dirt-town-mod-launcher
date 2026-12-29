Dirt Town Mod Launcher 1.4.12
Windows x64 • .NET Framework 4.8 • Unsigned installer and portable executable

Run Pitstop-Setup-x64.exe for a per-user installation and Start menu shortcut.
Alternatively extract the portable ZIP outside the game and open Pitstop.exe.
Windows may warn about unsigned applications. Use only a trusted release.
Uninstall through Windows Installed apps. Profiles, backups and mods stay in place.

MY MODS
Settings > Check mod updates at startup is on by default. The Garage shows
available updates and version changes for downloaded mods. Turn it off
to check manually with Refresh. Local file integrity checks always run.
Launcher and mod updates keep installed downloads and each player's
enabled or disabled selections. Only new downloads ask whether to enable.
Select Download on a card.
After the download, Yes enables the mod for Play. No keeps it disabled.
Blade Scale also needs Toolbox. Turning Toolbox off disables Blade Scale.
The shared loader is included. Mods are downloaded separately.

UPDATES
Settings > Check for updates checks the latest public GitHub release.
https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest
Setup retains the Pitstop filenames and existing Windows settings folders.
Settings > Auto-update offers three choices. Manual is the default.
Ask first checks at startup and prompts before downloading. Automatic checks
at startup, installs a newer stable version and reopens the installed launcher.
Leave the Garage open during the check. Updates are postponed during gameplay
and mod changes. Portable copies and manual checks always ask before installing.
Dirt Town Mod Launcher compares the installer size and SHA-256 with the release metadata.
This checks file integrity and relies on the GitHub repository being trusted.
The installer opens after Dirt Town Mod Launcher exits. Portable copies stay in place.

MOD UPDATES
Refresh in Garage or use Settings > Check mods. Choose Update on a card
to install an available update. Unsigned native mods come from
https://github.com/joshcarterky/dirt-town-mods/releases
The launcher checks the ZIP size and SHA-256 before saving the selected
mod and required dependencies under %LOCALAPPDATA%\Pitstop\Downloads.
They remain available offline. Only use releases from trusted publishers.

TOOLBOX
Enable Toolbox in Garage for the in-game menu. Long View has its own toggle.
Press Play and click Toolbox at the upper right of the main menu. Select Blade
Scale to edit its four settings. Long View uses the game camera controls.
Toolbox lists loader mods. Workshop items remain in the game and Library.
The first Toolbox, Long View or Big Bang launch needs a separate private game copy (about 332 MiB).
Its mod_configs folder persists between sessions. Save a profile to remember
the selected mods. Disabling Toolbox clears Blade Scale and keeps Long View.
The 8-player mod can be selected as a loader plugin. Multiplayer is unverified.
Do not run the standalone Toolbox installer for this launcher.

WORKSHOP
Library counts synced Workshop mods and maps together. Choose Maps to see sites.

CHECK A MOD
Choose Library > Check mod to inspect a ZIP or mod.toml without installing.
Import also checks automatically. Fix blocking errors, review dependency
warnings and use Copy report to share details with the author. The checker
does not run code or test gameplay. See the native plugin guide below.

NATIVE PLUGINS
Library > Mod format guide has copyable examples. Close Dirt Town, then
choose Check mod and Import mod. A plugin ZIP can look like this

  mods/WorldLedger/mod.toml
  mods/WorldLedger/WorldLedger.dll

Use one Windows x64 DLL up to 8 MiB with its UTF-8 mod.toml up to 64 KiB.
The plugin must support loader 4.1.7 and Steam build 27535554. List the
exact DLL in needs. Only the DLL and manifest are imported. Other files
and replacement loaders are ignored. Only trust known authors. A DLL runs
with your Windows permissions. The private copy is not a security sandbox.
Enable or disable it in Garage. To replace it, disable, delete and reimport.
Local native plugins are separate from GitHub downloads and content packs.

DELETE IMPORTED MODS
Close Dirt Town. In Library, choose Delete on a Selected or Parked import.
Confirm the folder to send the imported copy to the Windows Recycle Bin.
Saved profiles keep their references. Reimport the same version to reuse them.

FIRST RUN
1. Check the game and player folders in Settings. The default is the most recently
   modified numeric player folder if you have several. F5 rescans the library.
2. Close Dirt Town. In Backups, select Back up now before changing mods.
3. In Garage, download the 8-player mod and choose Yes or select local content in Library. Selections and profile
   changes are saved without placing any mods in the Steam installation.
4. Leave Steam running and press Play Dirt Town. The standard path uses Steam.
   8-player mod uses a private copy built from Steam build 27535554 at first Play.
   Allow roughly 332 MiB for this cache. The same player saves are used.
5. At the main menu use Check session to verify 8-player mod. ACTIVE requires a
   matching live signal. Steam may redirect launches to the original game.
   If activation fails, exit the game. Dirt Town Mod Launcher never falls back to modifying
   the original. Never combine player-limit mods. Match builds with your crew.

BIG BANG 1.0
In Garage, choose Enable Big Bang and then Play Dirt Town. This experimental mod raises the dynamite limit from 3 to 10 on Steam build 27535554. It works independently of the Toolbox menu. Profiles remember the selection. Disable Big Bang to restore the normal limit. Check mods/modloader.log in the private loader cache for "rock.toml edited". Test in a backed-up solo world first. Gameplay and multiplayer are unverified.

LONG VIEW 1.0
In Garage, choose Enable Long View and press Play Dirt Town with Steam open.
Scroll back in vehicle chase view or use Camera distance for up to 300%.
Cab view stays unchanged. You may need to zoom out again after restarting.
The launcher stages Dirt Town Mod Loader 4.1.7 and Long View in the private
cache for Steam build 27535554. No separate installation is needed.
Long View works independently of the Toolbox toggle. If you select the
8-player mod too, the launcher stages it as a plugin for the same loader.
Look for Long View ready in Cache\Dirt Town\27535554-Toolbox\mods\modloader.log.
If Steam opens the original copy, the camera change will be unavailable.

FEEDBACK
Choose Feedback beside a Garage mod. The optional message and versions
appear in the GitHub draft URL. Sign in, review and submit on GitHub.
To include a log, select a session, review and edit the excerpt, then
choose Save .txt. Drag the saved file into the draft only if you want it
to be public. Remove private details first. No logs upload automatically.
https://github.com/joshcarterky/dirt-town-mods/issues

LOGS
Open Logs to see local game, launcher and mod loader logs. Click Refresh
after a crash. Windows Application Error reports show the faulting module
and exception code when available. The reported module alone cannot
establish the root cause. Copy summary copies the explanation locally.
Use Open folder to read a full log beyond the last 64 KiB.

SESSION STORAGE
A fresh install puts Pitstop.exe at %LOCALAPPDATA%\Programs\Pitstop with Docs
and Uninstall subfolders. User settings and data are separate in
%LOCALAPPDATA%\Pitstop under Backups, Cache, Downloads, Packs, Profiles, Sessions and
Updates as needed. Cache is local game data. Do not redistribute it.
With Dirt Town Mod Launcher and the game closed, the Cache folder can be removed to reclaim
space. It is rebuilt next time you play with 8-player mod.

Play temporarily moves only selected, parked mod folders into the player's
AppData mods directory using session-specific names. Closing Dirt Town Mod Launcher during
a modded session minimizes it for cleanup. Wait for the game to exit and
Dirt Town Mod Launcher to finish before launching elsewhere. After a forced shutdown, reopen
Dirt Town Mod Launcher with the game closed and the same player selected to recover.
Game saves, settings and Workshop subscriptions remain shared with Steam play.

UPGRADING FROM 1.3.0
Existing Big Crew profiles still work. The Garage now calls this feature
8-player mod. Use the same release as your friends and compare group codes.
Download the mod in Garage. Leave the Steam game folder free of standalone DLLs.

UPGRADING FROM 1.2 OR EARLIER
Dirt Town Mod Launcher leaves previously installed DLLs and previously deployed local mods
alone. Existing player mods appear as Game and are controlled in Dirt Town.
Use the original installer to remove an old 8-player mod install if needed.
Re-import former local content after moving the original out of the game's
mods folder yourself. Re-save any profiles that refer to old folder names.

CONTENT
Download a trusted content mod manually from Nexus Mods or another source.
Close Dirt Town. Drop a ZIP, folder or mod.toml onto the launcher, or select
Library > Import mod. Extract RAR and 7z first. Select the mod.toml file in
the extracted folder. For DLL mods, see Native Plugins above. ZIPs can contain multiple separate mod folders. Review the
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
Save current records the selected native mods and local content.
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
8-player mod logs live under %LOCALAPPDATA%\8-player mod and may include local paths.
Player files live under %APPDATA%\Dirt Town\<player number>.
Wait for cleanup before uninstalling. Backups and parked mods are preserved.

BUILD
Source is in the Pitstop workspace folder. Use Windows with the .NET SDK 10,
.NET Framework 4.8 targeting pack and PowerShell. Run .\build.ps1 there.
Tests.exe --test requires the supported Steam install. It produces previews
and test.log. The release executable excludes the test harness.
8-player mod by aprismx is included under the MIT license. See LICENSE.txt.
