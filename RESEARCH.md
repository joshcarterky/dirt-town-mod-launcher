# Pitstop | Dirt Town launcher research

26 December 2026 • Product documentation, author descriptions and local compatibility testing

## Recommendation

Keep three decisions separate. First, can this game build accept a native mod? Second, which content is available to Dirt Town? Third, did the native mod activate in this process? Treating those as one green check would mislead a multiplayer host. The Garage shows the native state, Library shows content inventory, and Check session verifies 8-player mod after launch.

This comparison focuses on relevant workflows. It does not rank by download count or claim independent speed, reliability or usability benchmarks.

## What leading managers do well

| Reference | Useful behavior | Pitstop decision and tradeoff |
| --- | --- | --- |
| [Vortex profiles](https://www.nexusmods.com/skyrim/about/vortex) and [file conflicts](https://github.com/Nexus-Mods/Vortex/wiki/MODDINGWIKI-Users-General-Managing-File-Conflicts) | Separates playthroughs and lets players decide which competing files win. | Expose duplicate IDs with the affected titles. Block a foreign version.dll overwrite. Two competing native loaders cannot be safely reconciled with simple ordering. |
| [Mod Organizer 2 virtual filesystem](https://github.com/ModOrganizer2/usvfs/blob/master/README.md) | Makes a custom set of files visible to specific processes. | Avoid an additional native interception layer. Park local content outside the mods folder. This persists across game launches and affects launches outside Pitstop. |
| [r2modman profiles](https://github.com/ebkr/r2modmanPlus/wiki/Profiles) | Shares reproducible mod sets via files or codes. | Copy and paste a readable profile. Reject missing or version-mismatched local entries. Recipients need the same folders and versions. No hosting service or automatic acquisition. |
| [Gale features](https://github.com/Kesomannen/gale/wiki/Features) | Links profiles, dependencies, configuration and a central package catalog. | Check declared requirements locally and link to individual Workshop pages. A cached package is evidence of availability only. A missing dependency warning needs review in game. |
| [CurseForge custom profiles](https://support.curseforge.com/support/solutions/articles/9000197912) | Selects which files travel with a shared pack. | Keep private saves and configuration out of copied profiles. Copy mod list includes titles, versions and Workshop links for coordination. |
| [Prism Launcher commands](https://prismlauncher.org/wiki/help-pages/Custom-commands/) | Gives players control over actions before and after play. | Provide a specific pre-launch action with clear failure behavior. If the optional save ZIP fails, launch stops. No arbitrary commands from imported profiles. |

## Dirt Town constraints

The [Steam store](https://store.steampowered.com/app/5275590/Dirt_Town/) describes the base four-player game. The [developer updates](https://steamcommunity.com/app/5275590) document Workshop subscriptions, in-game switches, host content downloads and manifest requirements. A manager that moves Workshop folders risks disagreement with Steam. Pitstop indexes those folders and remote downloads read-only. Use the game to verify which are enabled.

[Dirt Town Mod Loader](https://www.nexusmods.com/dirttown/mods/87?tab=files) also uses version.dll. [Savage Loader](https://www.nexusmods.com/dirttown/mods/676) advertises its own eight-player and sharing features. Those are author claims. Interoperability has not been tested. Never stack player-limit mods. The existing 8-player mod installer is the source of truth for recognized DLL hashes, live signals and the supported executable.

## Recommended defaults

| Setting | Default | Reason |
| --- | --- | --- |
| Launch | Steam | Matches the detected installation. A manually selected executable switches to direct launch. |
| Content warnings | On | Folder presence can reveal duplicate packages or unmet minimum versions. Players can proceed after reviewing. |
| Live checks | On | Check the game and session every five seconds in Garage. Disable to reduce disk reads. |
| Minimize | Off | Keep the native status visible when testing a new build. |
| Automatic backup | Off | No retention limit. Enable before repeated mod testing if disk space permits. Always make a manual backup first. |

## What the implementation verifies

The launcher uses the exact 8-player mod 1.1.0 payload from the supplied installer. A recognized executable digest and Steam build 27535554, when a manifest exists, gate installation. A live confirmation also requires the matching process, loaded module and process-specific event. The group code covers the game build and 8-player mod binary only.

The library reads common single-line mod.toml fields, item IDs and numeric minimum versions. It is not a complete TOML validator. Preview pictures come from the game's local cache, matched by item ID, and can be stale. A local profile identifies content by folder, ID and declared version, without a full content hash. Save ZIPs contain only the selected player's saves directory.

## Release evidence and next tests

The local scan found 105 Workshop entries and two remote entries. Two Workshop manifests shared one ID. These are inventory observations, not a count of enabled mods. A separate test build used a temporary executable copy, mock process state and synthetic saves and manifests. Twelve assertions covered build refusal, process guards, recognized builds, preservation of foreign DLLs, ZIP round trips, imports, duplicates, requirements, profile changes and rollback. The release window also passed a startup and responsiveness check.

Before claiming multiplayer stability, verify a host and clients on the same build, compare codes, join, reconnect, save, reload and test a clean removal. Confirm with eight real players under load. For future releases, prioritize content fingerprints and a tested save restore flow before adding remote downloads.
