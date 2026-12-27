# Dirt Town Mod Launcher

A Dirt Town mod launcher for Windows with local mod profiles, Workshop inventory, save backups and Big Crew 1.1.0 support.

[Download the installer](https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest/download/Pitstop-Setup-x64.exe) · [Portable ZIP](https://github.com/joshcarterky/dirt-town-mod-launcher/releases/latest/download/Pitstop-Portable-x64.zip) · [All releases](https://github.com/joshcarterky/dirt-town-mod-launcher/releases)

![Dirt Town Mod Launcher artwork](hero.png)

## Install

The project was previously called Pitstop. The installer and ZIP keep their existing filenames for update compatibility. Your settings, profiles and backups stay in the same folders.

Choose **Pitstop-Setup-x64.exe** for a per-user installation with a Start menu shortcut, or extract **Pitstop-Portable-x64.zip** outside the game folder. Requires Windows 10 or later, x64 and .NET Framework 4.8. The binaries are unsigned.

Close the game before changing mods. Back up saves first. Big Crew is experimental and requires Steam build 27535554. Never combine player-limit mods. Workshop and remote folders are read-only in the launcher. Use Dirt Town to check which content is enabled.

See [the player guide](README.txt) and [design research](RESEARCH.md).

## Steam and mod isolation

The launcher reads the installed Steam game. Enabling mods or choosing a profile saves a selection. Click **Play Dirt Town** to stage those mods for the session. Standard play uses Steam. Experimental Big Crew uses a separate local runtime built from the supported Steam files, with about 332 MiB of cache space. Keep Steam running. Check session verifies activation.

The launcher returns its temporary content folders to storage after Dirt Town exits. Existing game content, Steam files and Workshop folders stay in place. Earlier permanent installs are left untouched. See the player guide for migration and crash recovery.

## Import and share mods

Drop a trusted Dirt Town content ZIP, mod folder or mod.toml onto the launcher. Review the contents, confirm the import and choose **Library → Parked → Enable**. Extract 7z and RAR archives first. Native loaders require separate installation.

Use **Packs → Build pack** to bundle local mods or **Add ZIP** to bring in your own pack. Review your files and redistribution rights before sharing. **Upload** opens a community post draft or publishes a release to your own public pitstop-packs repository through GitHub CLI after confirmation.

[Browse community packs](https://github.com/joshcarterky/dirt-town-mod-launcher/issues?q=is%3Aissue+in%3Atitle+%22%5BMod+Pack%5D%22) · [Start a pack post](https://github.com/joshcarterky/dirt-town-mod-launcher/issues/new?title=%5BMod%20Pack%5D%20)

## Build and release

1. Install the .NET 10 SDK, .NET Framework 4.8 targeting pack and Inno Setup 6 on Windows.
2. Run `./package.ps1 -SmokeTest` in PowerShell. This builds the installer and portable ZIP and tests a separate setup in a temporary directory with registration and shortcuts disabled.
3. On a machine with the supported game, run `Start-Process ./Tests.exe -ArgumentList '--test' -Wait` and review test.log. Local previews may contain player paths. Keep previews private.
4. For a release, use the assembly version in Crew.cs and matching tag such as v1.3.2. Publish only Pitstop-Setup-x64.exe, Pitstop-Portable-x64.zip and SHA256SUMS.txt from dist. Keep the setup filename stable.

The updater reads the latest public stable release from the repository configured in Updates.cs. It checks GitHub's SHA-256 digest and size before starting Setup with the player's consent. No GitHub access token is bundled. For a fork, change the repository before building.

Big Crew by aprismx is bundled under its [MIT license](LICENSE.txt). Dirt Town Mod Launcher is an unofficial fan project.
