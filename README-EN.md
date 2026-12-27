# NOCTURNE 1.0.0

**Four operators. One exit.** A standalone SPT 4.1.x mod by Nork.

Three short tones interrupt the raid. BASTION and MANTIS carry Mk47s, BREACH brings a drum-fed Saiga and GRIM carries a PKM. The team treats every other combatant as hostile. Once all four operators are confirmed, one eligible extraction stays open. Map transits keep their normal rules.

## Install

1. Close the game and server. Back up the entire `SPT_Runtime/user/profiles` directory outside the game folder.
2. For 0.9.0 use **Nocturne-1.0.0-update-from-0.9.0.zip**. Use **Nocturne-1.0.0-SPT-4.1.x.zip** for a fresh installation or an earlier release. Back up any custom replacements for the bundled WAVs before using the full archive.
3. Extract one archive next to `EscapeFromTarkov.exe` and merge folders. Replace the old files. Check that the game root contains `BepInEx/plugins/Nocturne/Nocturne.dll` and `SPT_Runtime/user/mods/Nocturne/Nocturne.Server.dll`. Keep both components at version 1.0.0.
4. Optionally run `Tools/Nocturne/verify.cmd` with the .NET 10 runtime on your PATH. It checks eleven runtime files and looks for duplicate DLL names. Review any FAIL entries. CUSTOM AUDIO identifies a replacement 24 kHz mono PCM16 WAV. The check leaves the installation untouched.
5. Start the server, then the client. Press **Insert** in the menu or raid. Apply changes before closing the panel. Russian EFT clients get the Russian interface. Other locales use English. The PA recordings are in Russian.

## First raid

Invulnerability starts enabled. For a conventional raid, review the independent weight, food, stamina and clothing bonuses as well. To test the squad quickly, set Factory Day to one minute and 100% before starting a raid. Restore the normal timing after the test.

| Map | Default minutes from raid start |
|---|---:|
| Factory day | 10 |
| Factory night | 15 |
| Ground Zero, both variants | 25 |
| The Lab | 25 |
| Interchange | 30 |
| Shoreline, Health Resort | 30 |

Extended raids keep the same elapsed-time schedule. Ordinary deployments can be disabled per map. A closed exit displays a warning on approach. Double-tap **O** to see previously discovered closures. Native requirements still apply to the open route. If there is no suitable route at deployment or the squad is incomplete, the mod leaves extraction available.

Once all four operators are confirmed dead, regular extractions resume regardless of who got the kills. Personally eliminating all four in a normal raid triggers a sweep in the next three eligible raids on any combat map. Each sweep begins 5–8 minutes after entry. The counter advances on raid entry, even if you leave early. Inspect BASTION’s BLACK CLEARANCE tag to see the remaining count.

## Equipment

Peacekeeper and Ref offer equipment at maximum loyalty for roubles and GP coins respectively. Equipment and inserts have a purchase limit of two per offer. Clothing purchases redeem permanent wardrobe unlocks for that profile. Reopen the client if the wardrobe has not refreshed.

| Item | Weight | Features |
|---|---:|---|
| N-01 | 500 g | Five class 6 inserts and a mounting shroud |
| Q4 Midnight | 150 g | Detachable thermal overlay and range display |
| N-02 | 1,550 g | Fifteen pairs of class 4 liners and class 6 plates |
| N-03 | 350 g | 25 cells in 13 pockets, worn with the N-02 |
| N-04 | 450 g | 8 × 15 cells |

The 40-piece kit weighs 3 kg before firearms, loot or an extra mask. Inserts have 2,500 durability each. The 1.0.0 inventory art uses the shipped 3D assets, including a mounted Q4 variant and three wear states for rigid inserts. The source pixel cache expires after 20 seconds without a new sprite.

Lower Q4 with the game's night-vision control. Glass and fabric reduce clarity. A solid obstruction suppresses the signal. Detection depends on loaded actors and colliders. Adjust the Q4 ray budget in PERFORMANCE if needed.

## Twisted Weapmod

**Insert → Twisted Weapmod → Apply** enables a second right-click action on weapons you own. Choose **Twisted Weapmod** to open EFT’s own preset editor. The regular **Edit preset** action keeps its normal filters.

Pick a real attachment point on the weapon or a mounted part. The expanded list includes weapon mods from the installed catalog. A launcher can occupy a scope socket. A handguard can come from another weapon family. The editor keeps EFT’s preview, parts list, assembly and purchase flow. You still need the physical parts to assemble the weapon. There are no built-in example builds.

**Ammunition follows the loaded magazine.** A live round already in the chamber fires first. After that, the magazine supplies the next cartridge, even if the barrel was designed for another caliber. An empty magazine supplies nothing. The native editor does not generate extra rounds or duplicate shots.

**Experimental workshop** is a separate button under **Insert → Twisted Weapmod**. It supports free placement on contact surfaces, personal blueprints and virtual parts. The separate editor's virtual changes only take effect when you explicitly apply them. Opening the native Twisted editor for the same weapon selects the physical build again. Existing blueprint files stay on disk.

EFT still controls screen availability, locked slots, animations and how many devices can be active. A selectable attachment can require an adapter for its custom behavior. Multiple independent launchers and every third-party script have not been verified in live play. Start with a spare weapon and a backed-up profile. Remove nonstandard combinations before disabling Twisted or uninstalling.

## Troubleshooting

Open **Insert → PERFORMANCE** to save a client report. Load the files below in the offline viewer `Tools/Nocturne/Nocturne-1.0.0-Report.html`. It accepts reports from 0.8.0, 0.9.0 and 1.0.0.

- `BepInEx/config/Nocturne/Diagnostics` contains client reports, the last raid and performance tables.
- `SPT_Runtime/user/mods/Nocturne/Diagnostics/server.txt` lists server checks and installed mods.
- A SHARED entry identifies multiple Harmony owners. Inspect the affected feature before concluding that a conflict exists.

The client disables itself if it detects Fika. Use standalone SPT only. The client compiled against 4.1.0–4.1.7 references and the server was built with Core 4.1.0. Tests use simulated game boundaries and synthetic profiles. A live raid, player hardware performance, checkout UI and the combined third-party mod list remain unverified. See **QA.txt**.

## Removing the mod

Close both programs and back up the profiles. The simplest rollback restores your pre-installation backup and removes both Nocturne mod folders. This discards later profile progress. To preserve progress, first switch to stock clothing, remove unrelated contents from custom containers and use stock inserts in other carriers. Review insurance and mail. Close the game and server again. Use `Tools/Nocturne/check.cmd` followed by `copy.cmd` for a separate cleaned copy. If the check reports unresolved references, resolve them before removing the mod. Test the copy in a separate installation. The tools do not overwrite live profiles.

## Source build

From the source archive, use the .NET 10 SDK and run `./Build.ps1 -SPT 'D:\SPT'` in PowerShell. The script downloads the pinned hollow reference if absent and checks its SHA-256. It writes to `release/`. The source includes the packed Blender scene, rendering scripts and tests. The full Russian manual includes the asset build commands.
