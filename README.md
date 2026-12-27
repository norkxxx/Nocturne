# NOCTURNE

![An N.O.C. operator wearing the N-01 helmet and Q4 Midnight optics](docs/cover.png)

**Four operators. One exit.** A standalone mod for SPT 4.1.x by [Nork](https://github.com/norkxxx).

[Download 1.0.0](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-SPT-4.1.x.zip) · [Release notes](https://github.com/norkxxx/Nocturne/releases/tag/v1.0.0) · [Watch the teaser](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-Teaser.mp4) · [Руководство на русском](NOCTURNE-RU.md)

Three short tones cut through the raid. A voice on the PA orders everyone out. Check your extracts. The N.O.C. team has arrived, and the last open route is close to where they entered.

You can try to slip past them, take a transit, or stay and fight. If you kill all four yourself, the next three raids get a lot more interesting.

> [!IMPORTANT]
> **Invulnerability is on by default.** For a regular fight, press **Insert**, turn it off in **God Mode**, review the separate weight, stamina, nutrition and clothing bonuses, then select **Apply**. The settings panel does not pause the raid.

## Install or update

| Your setup | Download one archive |
| --- | --- |
| New install, an older version, or missing files | [Full mod · 32.5 MiB](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-SPT-4.1.x.zip) |
| A working copy of **0.9.0** | [Update from 0.9.0 · 1.7 MiB](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-update-from-0.9.0.zip) |

1. Close the game and server. Back up `SPT_Runtime/user/profiles` outside the game folder. Save any custom voice files before using the full download.
2. Extract the archive beside `EscapeFromTarkov.exe`. Merge folders and replace existing files. Both DLLs must be at version **1.0.0**.
3. Start the server, then the client. Press **Insert** in the menu or in a raid. Changes take effect when you select **Apply**.

<details>
<summary>Check the installation</summary>

These paths start at the folder containing the game executable.

| Component | Path |
| --- | --- |
| Client | `BepInEx/plugins/Nocturne/Nocturne.dll` |
| Server | `SPT_Runtime/user/mods/Nocturne/Nocturne.Server.dll` |
| Optional verifier | `Tools/Nocturne/verify.cmd` |

The verifier needs the .NET 10 runtime on your PATH. It checks eleven files and looks for duplicate DLLs. A supported replacement recording is marked `CUSTOM AUDIO`. Check any `FAIL` entry before starting the game.

GitHub’s automatic **Source code** downloads are for developers. The full mod ZIP above contains the compiled client and server.

</details>

## When the sector closes

BASTION and MANTIS carry Mk47s. BREACH brings a drum-fed Saiga. GRIM has a PKM. They treat everyone outside their team as hostile, including other bots.

- **Lockdown.** Once all four deploy, one eligible regular extract stays open. It keeps its usual requirements. Map transits keep working. If deployment is incomplete or there is no suitable route, the mod leaves extraction available.
- **Recon.** Approach a blocked extract to discover its status. Double-tap **O** to check it again.
- **Release.** One surviving operator keeps the lockdown in place. All four must die to restore regular extracts. Any combatant can land the final shot.
- **Retaliation.** Get all four kills yourself during an ordinary deployment and the squad will hunt you **5–8 minutes** into each of the next **three eligible raids** on any combat map. The counter advances on entry, even if you leave early. Inspect BASTION’s **BLACK CLEARANCE** tag to check the count.

### Default deployment times

Times run from the start of the raid. Extending a raid leaves the squad’s arrival time unchanged.

| Location | Minutes elapsed |
| --- | ---: |
| Factory, day | 10 |
| Factory, night | 15 |
| Ground Zero, both variants | 25 |
| The Lab | 25 |
| Interchange | 30 |
| Shoreline, Health Resort | 30 |

For a quick first encounter, set daytime Factory to **1 minute** and **100%** in the N.O.C. panel before starting a raid. Set a map to zero minutes to disable its ordinary deployment. Retaliation has separate settings.

## The 3 kg kit

![N.O.C. armor, helmet, harness and field equipment in a studio render](docs/kit.png)

Peacekeeper and Ref carry the gear at maximum loyalty for roubles and GP coins respectively. Each equipment or insert offer has a two-unit purchase limit. Clothing purchases unlock the upper and lower outfit pieces for your profile. Restart the client if the wardrobe needs a refresh.

| Component | Weight | Features |
| --- | ---: | --- |
| N-01 helmet | 500 g | Five class 6 inserts and a mounting shroud |
| Q4 Midnight | 150 g | Removable thermal unit with range readout |
| N-02 armor | 1,550 g | Fifteen pairs of class 4 liners and class 6 plates |
| N-03 rig | 350 g | 25 cells in 13 pockets, worn over the N-02 |
| N-04 pack | 450 g | 8 × 15 cells |

The total includes the installed inserts. Each insert has 2,500 durability. The helmet icon changes when you mount Q4. Plate icons show three stages of wear.

Lower Q4 with the game’s night-vision control. Glass softens a heat signature, fabric blurs it further, and solid cover hides it. Detection depends on actors and colliders loaded by the game. Tune the Q4 ray budget in **Performance**.

## Twisted Weapmod

**Insert → Twisted Weapmod → Apply** enables a second right-click action on weapons you own. Choose **Twisted Weapmod** to open EFT’s own preset editor. The regular **Edit preset** action keeps its normal filters.

Pick a real attachment point on the weapon or a mounted part. The expanded list includes weapon mods from the installed catalog. A launcher can occupy a scope socket. A handguard can come from another weapon family. The editor keeps EFT’s preview, parts list, assembly and purchase flow. You still need the physical parts to assemble the weapon. There are no built-in example builds.

**Ammunition follows the loaded magazine.** A live round already in the chamber fires first. After that, the magazine supplies the next cartridge, even if the barrel was designed for another caliber. An empty magazine supplies nothing. The native editor does not generate extra rounds or duplicate shots.

**Experimental workshop** is a separate button under **Insert → Twisted Weapmod**. It supports free placement on contact surfaces, personal blueprints and virtual parts. The separate editor's virtual changes only take effect when you explicitly apply them. Opening the native Twisted editor for the same weapon selects the physical build again. Existing blueprint files stay on disk.

EFT still controls screen availability, locked slots, animations and how many devices can be active. A selectable attachment can require an adapter for its custom behavior. Multiple independent launchers and every third-party script have not been verified in live play. Start with a spare weapon and a backed-up profile. Remove nonstandard combinations before disabling Twisted or uninstalling.

## Compatibility and support

- **Standalone SPT 4.1.x only.** The client disables itself if it detects Fika. The UI follows the game language, with Russian and English available. Radio announcements are in Russian.
- **Validation.** The client compiled against 4.1.0–4.1.7 references. Server tests used Core 4.1.0. The [test record](QA.txt) covers simulated raids, workshop builds, inventory art and synthetic profiles. Live raids, trader checkout, frame rates and combined SAIN/MOAR loadouts still need in-game testing.
- **Diagnostics.** Save a report in **Insert → Performance**. Open `Tools/Nocturne/Nocturne-1.0.0-Report.html` locally and load the reports from `BepInEx/config/Nocturne/Diagnostics`. Server checks are in `SPT_Runtime/user/mods/Nocturne/Diagnostics/server.txt`.
- **Bug reports.** [Open an issue](https://github.com/norkxxx/Nocturne/issues/new) with your SPT version, map, installed mods, steps to reproduce and the relevant log excerpt. Remove personal paths and account identifiers before posting.

## Safe removal

Back up your profiles first. Restoring a pre-installation backup and removing both Nocturne folders rolls back later progress. To keep progress, switch to stock clothing, empty custom containers and remove N.O.C. inserts from other carriers. Review insurance and mail. Close the client and server, run `Tools/Nocturne/check.cmd`, resolve outstanding references, then run `copy.cmd`. Test the cleaned copy in a separate installation before switching over. See the [removal guide](README-EN.md#removing-the-mod).

## Build from source

For the complete development tree, including large binary assets, extract the [source archive with Blender scene](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-source-Blender.zip). If you use a Git clone, copy the Assets directory and NOC-Model.blend from that archive into the clone. With the .NET 10 SDK and a local SPT 4.1.x installation, run the following from the source root in PowerShell.

```powershell
./Build.ps1 -SPT 'D:\SPT'
```

The script verifies the pinned reference, builds the client and server, runs the test suites and writes the package to `release/`. The [art guide](Art/Release/README.md) covers the inventory renderer and teaser.

[Media kit](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-Media.zip) · [SHA-256 checksums](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/SHA256SUMS.txt)

*The images and teaser show studio renders of the mod’s models and UI previews. They were produced outside a live raid.*
