# Dirt Town Mod Launcher

Manage Dirt Town mods on Windows. Save profiles, browse your Workshop inventory, back up saves and launch with selected mods.

[Download the installer](https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest/download/Pitstop-Setup-x64.exe) · [Portable ZIP](https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest/download/Pitstop-Portable-x64.zip) · [All releases](https://github.com/joshcarterky/dirt-town-mod-launcher/releases)

![Original Dirt Town Mod Launcher artwork](hero.png)

## Garage

Use **My mods** to enable or disable each mod before pressing **Play Dirt Town**. Blade Scale enables Toolbox automatically. Turning off Toolbox also turns off Blade Scale. Workshop content stays in **Library**.

To upgrade from 1.4.0, close Dirt Town and choose **Settings → Check for updates**. After upgrading, choose **Settings → Auto-update** to set your preference. Automatic installation requires the installed launcher. Portable copies prompt first.

## Updating mods

Choose **Settings → Check mods** for [Dirt Town Mods](https://github.com/joshcarterky/dirt-town-mods). Stable packs update all five existing mod slots independently of launcher releases. Startup checks also check mods when the launcher is current. Native downloads always require consent. The launcher checks the size, SHA-256 and fixed archive layout before replacing the local pack. This relies on the publisher and GitHub being trusted. The loader stays embedded. Profile names remain stable across versions.

## Toolbox and Blade Scale

Enable **Toolbox** in the Garage to open the in-game settings menu. Turn on **Blade Scale** to adjust the HUD from that menu. Your profile remembers the selection, and the launcher keeps the settings when it cleans up after play.

## Long View

In Garage, choose **Enable** on Long View and then **Play Dirt Town**. Scroll out to 300% in vehicle chase view. The launcher bundles the plugin and loader for Steam build 27535554. Save the selection in Profiles, on its own or with the 8-player mod and Toolbox.

## Big Bang

In Garage, choose **Enable** on Big Bang and then Play Dirt Town. This experimental mod raises the dynamite limit from 3 to 10 on Steam build 27535554. It works independently of the Toolbox menu. Profiles remember the selection. Disable Big Bang to restore the normal limit. Check mods/modloader.log in the private loader cache for "rock.toml edited". Test in a backed-up solo world first. Gameplay and multiplayer are unverified.

## Install

The project was previously called Pitstop. The installer and ZIP keep their existing filenames for update compatibility. Your settings, profiles and backups stay in the same folders.

Choose **Pitstop-Setup-x64.exe** for a per-user installation with a Start menu shortcut, or extract **Pitstop-Portable-x64.zip** outside the game folder. Requires Windows 10 or later, x64 and .NET Framework 4.8. The binaries are unsigned.

Close the game before changing mods. Back up saves first. 8-player mod is experimental and requires Steam build 27535554. Never combine player-limit mods. Workshop and remote folders are read-only in Dirt Town Mod Launcher. Use Dirt Town to check which content is enabled.

See [the player guide](README.txt) and [design research](RESEARCH.md).

## Auto-update

Choose **Settings → Auto-update**. Manual checks only on request. Ask first checks at startup and prompts before downloading. Automatic installs verified stable updates and restarts the installed launcher. Stay on the Garage screen during the check. Automatic installation skips active games and mod operations. Portable copies always prompt.

## Steam and mod isolation

Dirt Town Mod Launcher reads the installed Steam game. Enabling mods or choosing a profile saves a selection. Click **Play Dirt Town** to stage those mods for the session. Standard play uses Steam. Native mods use a private cache for build 27535554. Allow about 332 MiB for the loader cache and another 332 MiB if you also use the standalone 8-player mode. Keep Steam running. Check session verifies activation.

Dirt Town Mod Launcher returns its temporary content folders to storage after Dirt Town exits. Existing game content, Steam files and Workshop folders stay in place. Earlier permanent installs are left untouched. See the player guide for migration and crash recovery.

## Import and share mods

Drop a trusted Dirt Town content ZIP, mod folder or mod.toml onto Dirt Town Mod Launcher. Review the contents, confirm the import and choose **Library → Parked → Enable**. Extract 7z and RAR archives first. Native loaders require separate installation.

Use **Packs → Build pack** to bundle local mods or **Add ZIP** to bring in your own pack. Review your files and redistribution rights before sharing. **Upload** opens a community post draft or publishes a release to your own public pitstop-packs repository through GitHub CLI after confirmation.

[Browse community packs](https://github.com/joshcarterky/dirt-town-mod-launcher/issues?q=is%3Aissue+in%3Atitle+%22%5BMod+Pack%5D%22) · [Start a pack post](https://github.com/joshcarterky/dirt-town-mod-launcher/issues/new?title=%5BMod%20Pack%5D%20)

## Build and release

1. Install the .NET 10 SDK, .NET Framework 4.8 targeting pack and Inno Setup 6 on Windows.
2. Run `./package.ps1 -SmokeTest` in PowerShell. This builds the installer and portable ZIP and tests a separate setup in a temporary directory with registration and shortcuts disabled.
3. Set the GAME environment variable to the supported dirttown.exe path, then run `Start-Process ./Tests.exe -ArgumentList '--test','--isolated' -Wait` and review test.log. Local previews may contain player paths. Keep previews private.
4. For a release, use the assembly version in Crew.cs and matching tag such as v1.4.4. Publish only Pitstop-Setup-x64.exe, Pitstop-Portable-x64.zip and SHA256SUMS.txt from dist. Keep the setup filename stable.

The updater reads the latest public stable release from the repository configured in Updates.cs. It checks GitHub's SHA-256 digest and size before starting Setup with the player's consent. No GitHub access token is bundled. For a fork, change the repository before building.

8-player mod by aprismx is bundled under its [MIT license](LICENSE.txt). Dirt Town Mod Launcher is an unofficial fan project.
