# Dirt Town Mod Launcher

Manage Dirt Town mods on Windows. Save profiles, browse your Workshop inventory, back up saves and launch with selected mods.

[Download the installer](https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest/download/Pitstop-Setup-x64.exe) · [Portable ZIP](https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest/download/Pitstop-Portable-x64.zip) · [All releases](https://github.com/joshcarterky/dirt-town-mod-launcher/releases)

![Original Dirt Town Mod Launcher artwork](hero.png)

## Garage

Use **My mods** to enable or disable each mod before pressing **Play Dirt Town**. Blade Scale enables Toolbox automatically. Turning off Toolbox also turns off Blade Scale. Library counts Workshop mods and maps together by Steam item ID. **Maps** filters the list to sites. Both folders stay read-only.

To upgrade from 1.4.0, close Dirt Town and choose **Settings → Check for updates**. After upgrading, choose **Settings → Auto-update** to set your preference. Automatic installation requires the installed launcher. Portable copies prompt first.

## Updating mods

Turn **Settings → Check mod updates at startup** on or off independently of launcher updates. Local file checks always run. When enabled, the Garage compares downloaded versions with [Dirt Town Mods releases](https://github.com/joshcarterky/dirt-town-mods/releases) when the launcher opens. Use **Refresh** or **Settings → Check mods** to check again. Choose **Download** on a card. After verification, **Yes** selects it for Play. **No** leaves it downloaded and disabled. Select **Update** when a newer release is available. Updates keep installed downloads and each player’s enabled or disabled selections. Only a first download asks whether to enable the mod. The launcher includes the shared loader only. Downloads remain available offline.

GitHub supplies each ZIP's size and SHA-256. Only trust mods from a publisher you trust. The five original cards share a release ZIP. Only the selected mod and required dependencies are saved. Standalone stable releases use tags such as **true-mph-v1.0** with one ZIP containing **mods/TrueMPH/mod.toml** and **mods/TrueMPH/TrueMPH.dll**. The launcher ignores standalone installers and replacement loaders. The catalog checks the 100 most recent releases.

## Toolbox and Blade Scale

Enable **Toolbox** in the Garage to open the in-game settings menu. Turn on **Blade Scale** to adjust the HUD from that menu. Your profile remembers the selection, and the launcher keeps the settings when it cleans up after play.

## Long View

In Garage, choose **Enable** on Long View and then **Play Dirt Town**. Scroll out to 300% in vehicle chase view. Download the plugin in the Garage for Steam build 27535554. Save the selection in Profiles, on its own or with the 8-player mod and Toolbox.

## Big Bang

In Garage, choose **Enable** on Big Bang and then Play Dirt Town. This experimental mod raises the dynamite limit from 3 to 10 on Steam build 27535554. It works independently of the Toolbox menu. Profiles remember the selection. Disable Big Bang to restore the normal limit. Check mods/modloader.log in the private loader cache for "rock.toml edited". Test in a backed-up solo world first. Gameplay and multiplayer are unverified.

## Install

The project was previously called Pitstop. The installer and ZIP keep their existing filenames for update compatibility. Your settings, profiles and backups stay in the same folders.

Choose **Pitstop-Setup-x64.exe** for a per-user installation with a Start menu shortcut, or extract **Pitstop-Portable-x64.zip** outside the game folder. Requires Windows 10 or later, x64 and .NET Framework 4.8. The binaries are unsigned.

Close the game before changing mods. Back up saves first. 8-player mod is experimental and requires Steam build 27535554. Never combine player-limit mods. Workshop and remote folders are read-only in Dirt Town Mod Launcher. Use Dirt Town to check which content is enabled.

See [the player guide](README.txt) and [design research](RESEARCH.md).

## Feedback

Choose **Feedback** on a Garage card to report a bug, describe a crash, suggest a change or leave feedback. The optional public message, mod name, release, launcher version and game build travel in the draft URL. Sign in to GitHub, review the draft and submit it to [Dirt Town Mods issues](https://github.com/joshcarterky/dirt-town-mods/issues).

To include a log, choose a session, edit the preview and use **Save .txt**. Check for names, addresses and private details before dragging the saved file into the GitHub issue. The preview filters some common identifiers but cannot guarantee anonymity. Public attachments upload when added to GitHub. No logs are sent by the launcher.

## Logs

Open **Logs** to review recent Dirt Town sessions, the mod loader, launcher and 8-player logs. **Refresh** checks for new entries. The tab shows up to 25 matching Windows application errors in the last 30 days. It links game sessions to crash reports by process ID and time. The reported module identifies where the fault surfaced. More testing may be needed to find the trigger.

The viewer reads the last 64 KiB of each selected file. **Copy summary** copies the explanation without attaching logs. Review any data you share for private details.

## Auto-update

Choose **Settings → Auto-update**. Manual checks only on request. Ask first checks at startup and prompts before downloading. Automatic installs verified stable updates and restarts the installed launcher. Stay on the Garage screen during the check. Automatic installation skips active games and mod operations. Portable copies always prompt.

## Steam and mod isolation

Dirt Town Mod Launcher reads the installed Steam game. Enabling mods or choosing a profile saves a selection. Click **Play Dirt Town** to stage those mods for the session. Standard play uses Steam. Native mods use a private cache for build 27535554. Allow about 332 MiB for the loader cache and another 332 MiB if you also use the standalone 8-player mode. Keep Steam running. Check session verifies activation.

Dirt Town Mod Launcher returns its temporary content folders to storage after Dirt Town exits. Existing game content, Steam files and Workshop folders stay in place. Earlier permanent installs are left untouched. See the player guide for migration and crash recovery.

## Delete imported mods

In **Library**, find an imported copy in **Selected** or **Parked**, choose **Delete** and review the folder before confirming. Close Dirt Town first. Windows will try to move the imported folder to the Recycle Bin. The launcher clears that mod from the current selection. Your original ZIP, source folder and saved profiles stay in place. Reimport the same version to reuse a profile that references it.

## Native DLL imports

See **Library → Mod format guide** for copyable examples. Close the game and choose **Check mod**, then **Import mod**. Choose a ZIP, the extracted mod.toml or the plugin DLL alongside its manifest. A Windows DLL runs with your permissions. A private game copy protects the Steam installation during staging, but cannot sandbox third-party code. Only approve a publisher you trust.

Example layout for a standalone plugin

~~~text
WorldLedger.zip
└── mods/
    └── WorldLedger/
        ├── mod.toml
        └── WorldLedger.dll
~~~

Example manifest for a compatible plugin

~~~toml
name = "WorldLedger"
version = "1.0"
loader = "4.1.7"
game = ["8bc760ee0dcf"]
enabled = true
needs = ["WorldLedger.dll"]
~~~

Keep the author's actual version, event list and settings. The example illustrates packaging only. The plugin must support Windows x64, Dirt Town Mod Loader 4.1.7 and Steam build 27535554. One self-contained DLL up to 8 MiB and one UTF-8 manifest up to 64 KiB are supported. Use a quoted numeric version and list the exact DLL filename in needs. Other assets, installers and replacement loaders are ignored. Native imports cannot be shared through content packs.

Choose whether to enable the imported mod in Garage. Play stages the selected files in the private game copy. **Logs → Mod loader** shows runtime results. Local imports are independent of GitHub downloads. To replace one, disable and delete it in Garage, then import the new build. Saved profiles identify the exact imported package.

## Import checks

Choose **Library → Check mod** to inspect a ZIP or an extracted mod.toml without installing it. The same checks run during import. **Copy report** includes findings and suggested fixes. Review the text before sharing.

Fix blocking errors first. Warnings about dependencies can be handled before play. The checker reads package paths, manifest IDs, item file entries and declared requirements. It does not execute the mod, fully validate TOML or test in-game behavior. Compatible native plugins follow a separate review and confirmation step.

## Import and share mods

Drop a trusted Dirt Town content ZIP, mod folder or mod.toml onto Dirt Town Mod Launcher. Review the contents, confirm the import and choose **Library → Parked → Enable**. Extract 7z and RAR archives first. Native plugins use the launcher’s built-in loader.

Use **Packs → Build pack** to bundle local mods or **Add ZIP** to bring in your own pack. Review your files and redistribution rights before sharing. **Upload** opens a community post draft or publishes a release to your own public pitstop-packs repository through GitHub CLI after confirmation.

[Browse community packs](https://github.com/joshcarterky/dirt-town-mod-launcher/issues?q=is%3Aissue+in%3Atitle+%22%5BMod+Pack%5D%22) · [Start a pack post](https://github.com/joshcarterky/dirt-town-mod-launcher/issues/new?title=%5BMod%20Pack%5D%20)

## Build and release

1. Install the .NET 10 SDK, .NET Framework 4.8 targeting pack and Inno Setup 6 on Windows.
2. Run `./package.ps1 -SmokeTest` in PowerShell. This builds the installer and portable ZIP and tests a separate setup in a temporary directory with registration and shortcuts disabled.
3. Set the GAME environment variable to the supported dirttown.exe path, then run `Start-Process ./Tests.exe -ArgumentList '--test','--isolated' -Wait` and review test.log. Local previews may contain player paths. Keep previews private.
4. For a release, use the assembly version in Crew.cs and matching tag such as v1.4.12. Publish only Pitstop-Setup-x64.exe, Pitstop-Portable-x64.zip and SHA256SUMS.txt from dist. Keep the setup filename stable.

The updater reads the latest public stable release from the repository configured in Updates.cs. It checks GitHub's SHA-256 digest and size before starting Setup with the player's consent. No GitHub access token is bundled. For a fork, change the repository before building.

The 8-player mod by aprismx is available separately under its [MIT license](LICENSE.txt). Dirt Town Mod Launcher is an unofficial fan project.
