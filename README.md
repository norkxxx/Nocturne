# NOCTURNE

![An N.O.C. operator wearing the N-01 helmet and Q4 Midnight optics](docs/cover.png)

**Four operators. One exit.** A standalone mod for SPT 4.1.x by [Nork](https://github.com/norkxxx).

[Download Nocturne 1.0.0 for SPT 4.1.x](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0-exterior-r3/Nocturne-1.0.0-SPT-4.1.x.zip) · [Release notes](https://github.com/norkxxx/Nocturne/releases/tag/v1.0.0-exterior-r3) · [Watch the teaser](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-Teaser.mp4) · [Руководство на русском](NOCTURNE-RU.md)

Three short tones cut through the raid. A voice on the PA orders everyone out. Check your extracts. The N.O.C. team has arrived, and the last open route is close to where they entered.

You can try to slip past them, take a transit, or stay and fight. If you kill all four yourself, the next three raids get a lot more interesting.

> [!IMPORTANT]
> **Player cheats are off by default.** Solo settings are opt-in. The panel does not pause the raid.

**Exterior R3 · 1.0.0.** Close the game and server. Back up any custom audio. Extract `Nocturne-1.0.0-SPT-4.1.x.zip` beside `EscapeFromTarkov.exe`, replacing both DLLs and the full Assets folder together. Keep your map settings and sweep file.

**Solo SPT.** Invulnerability, weight override, unlimited stamina, food and water override, uniform bonuses, fabric armor, reduced wear and Twisted start off. Opt in with Insert or F12. The new `[Solo]` section ignores the previous eight switches. Normal gear wear applies with the override off. Salvo guard applies only to NOC squad members.

**Fika.** Clients keep gear visuals only. Commands, squad timers, the control panel and gameplay effects are disabled. Headless installs no client hooks. The Fika server blocks kit delivery, wardrobe recovery and model writes for all names. Access stays locked without a solo confirmation from `/nocturne/access`. If locked on standalone SPT, check both DLL versions and restart the game after the server is ready.

![Forge Solo front and rear gear fit](docs/forge-solo.png)

**Weave / Exterior R3.** The optional NOC-Exterior-R3.blend export contains 15 camera and lighting setups sharing one set of LOD0 meshes and packed maps. The four geometry and texture levels are described in [WEAVE-RU.md](WEAVE-RU.md). A complete actor with Q4 uses 2,485,852, 1,242,926, 621,464 or 310,732 triangles depending on distance. The expected load marker is `LOD=4`. The source includes four independent mesh banks, 4096/2048/1024/512 px PBR atlases and per-part cavity data. Open NOC-Weave.blend alongside Assets to compare the four scenes. Open NOC-KAP-02.blend to inspect the four interior N-02 pads as 60 separately selectable mesh objects, including 18 raised cushions and their bindings. Keep the Assets directory next to the file. Run `bash Art/Weave.sh` to recreate the large generated Blender scenes from the GitHub project. The playable release includes the client, server and recovery tool. Real raids and in-game frame rates still need testing.

### NOC squad protection

**F12 → NOC → Salvo guard** is enabled by default for confirmed members of the current NOC squad only. Disable it for a comparison with ordinary EFT damage. Weapons, ammo, other AI and the local player keep their existing settings. Looting the equipment does not transfer the bonus.

The N-01 checks the corresponding helmet insert. The N-02 checks both the corresponding class 6 plate and class 4 liner. The weaker layer determines protection. A missing, foreign or broken insert disables the extra protection on that section. Hits without a specific collider require all sections covering the affected body part.

At 2000/2500 durability or above, an individual hit can cost at most 15% of the body part’s maximum health and a fixed 0.35 second interval can cost at most 45%. Each operator and health pool has an independent interval. The limits apply to damage remaining after EFT armor. A wounded operator can still die. Below 2000 the bonus fades linearly. At full strength a limited hit suppresses new bleeding. Blast, fragment and fire damage within 0.35 seconds of a bullet or blunt impact are eligible. Timing can also include another source striking in that interval. Falls, existing bleeding, damage transferred from a destroyed part, isolated blasts and third-party direct kills are outside this rule.

**Validation.** Check `NOC ARMOR` at arrival for `N-01 5/5` and `N-02 15/15 + 15/15`. With `Armor log` on, the first 80 native armor and health entries per operator include the ammo ID, collider and native response or the section condition and damage before and after the limit. The `noc_status` guard count tracks reduced damage events for the current squad. A shot may cause several events.

**Preparation.** Squad preparation pauses after three phase timeouts or a total of 120 seconds of attempts. Use `noc_status` to see the last phase and `noc_spawn` to resume. Placement, announcements and the game's spawn confirmation are separate. The deadline does not guarantee arrival. Sweep credit waits for all four confirmations.

### Calling another squad

Reserve defaults to 30 minutes from raid start. An early `noc_spawn` brings forward the scheduled squad. Even if it dies, the original timer cannot send another squad. During preparation or while anyone in the squad survives, the command reports status. After four confirmed deaths, enter `noc_spawn` again to request the next squad, shown as `#2`, `#3` and so on. Personal kills must come from the same squad. A raid can consume at most one sweep stage.

Each group, including a manual recall, gets a warning once its loadout and positions are ready. In the Insert menu enable announcements or check **F12 → NOC** for `PA` and `PA volume` (65% by default). Use `noc_status` to check playback.

| Status | Meaning |
|---|---|
| PA START / PLAYING | Playback requested / Unity audio samples are advancing. |
| PA PLAYED / UNVERIFIED | The clip interval ended with / without observed audio progress. This cannot verify physical audio output. |
| PA OFF / MUTED | Announcements disabled / announcement volume set to zero. |
| PA RETRY / FAILED | A stalled or interrupted clip gets one retry on a new audio source. Dispatch continues if the retry fails. |
| PA NO CLIP | Check the WAV files in the mod assets folder. |

With exit control enabled, each new group waits for four confirmations and a viable escape route before blocking exits. After the last death, normal extraction rules resume.

### Reserve and sweeps

Open **Insert → N.O.C. → Maps and timing → Reserve** or **F12 → NOC minutes → rezervbase**. The default is 30 minutes from raid entry with the standard 100% chance. Zero disables normal deployments on Reserve. Manual calls and sweeps remain available. Try 1 minute at 100% before a test raid. The PA should start around 00:48 if profiles and positions are ready. A delayed group waits for the entire announcement.

Only four unique confirmations consume a sweep stage. Early death or extraction with zero to three confirmations preserves the stage. Death later in the raid leaves it consumed. Four personal kills in a normal encounter, including a manual dispatch, immediately arm the next three sweep encounters by default. Kills during a sweep do not extend it.

Use `noc_status` to see the attempt number, stage and elapsed time. After 30 seconds in `PROFILES`, the next attempt requests profiles individually with 20 seconds per request. A stalled `POOL` stage retries the same outfitted group at higher priority after 45 seconds. Retry delay is three seconds. After three timeouts use `noc_spawn` to resume. The same squad can only be submitted once. The PA starts after preparation and placement. If exit control is enabled, it waits for all four confirmations and a usable escape route.

### Equipment

New groin and rear guards, shoulder plates, helmet and visor rims, four Q4 optics, harness straps, pouches, pack, clothing, gloves and boots. Confirmed squad members wear the same uniform as the player. Their gear switches at 25 / 60 / 150 m, with reverse thresholds of 130 / 50 / 20 m. Scope magnification reduces the effective distance for actors in the sight. Previews and the local character retain full detail.

## Console commands

In a standalone raid, open the game console, type a command and press Enter. Enable **N.O.C. squad** first.

| Command | Result |
| --- | --- |
| `noc_status` | Shows the map, elapsed time, countdown, preparation, delays and confirmed operators. |
| `noc_spawn` | Skips the map timer and chance check. After group preparation and placement, three tones and a voice announcement play. |

Enable Announcements to hear the PA. Manual deployment uses the same volume, spatial echo and lead as automatic deployment. The default lead is 12 seconds and longer clips can finish. Sweeps use the sweep recording. Check `noc_status` for the countdown. Repeating the command leaves playback intact. With announcements off, dispatch proceeds as soon as the squad and positions are ready.

The player must be alive. The command accelerates an existing sweep and reuses pending work. Repeating it during deployment reports status. After four confirmed deaths the command calls another squad. Exit lockdown and personal kill rules still apply. The Labs default of 25 minutes is measured from raid start.

Allow time for loading. Check `noc_status` for `4/4`. Placement retries every 5 seconds. The counters show eligible zones, unblocked anchors and valid navigation samples at least 15 m away. Each anchor needs room for three more positions.

Look for `NOC console ready` in `BepInEx/LogOutput.log`. With raid reports enabled, see `N.O.C. / raid events` in `BepInEx/config/Nocturne/Diagnostics/last-raid.txt`. SKIP records a scheduling decision, WAIT records placement delays, DISPATCH records submission, and JOIN confirms an operator.

Confirmed N.O.C. operators keep their jacket and pants if a pooled raider skin resets. They use the same armor fitting code as the player.

## Install or update

**1.0.0 · forge-solo** keeps five protective inserts and one N-01 shroud for Q4, GPNVG or TATM. Remove any accessories attached via old extra slots before updating. Install the updated client and all patch assets together. Look for `NOCTURNE 1.0.0 · forge-solo` and `NOC / models ready 29` in the BepInEx log.

Two tabs suspend the broader groin protector below the belt. The N-03 straps and padding share a smooth curve. The N-04 compact window mounts the bag directly on the preview turntable and shows its icon while the model is unavailable.

If cold surfaces look too dark, raise **F12 → NOCTURNE → Q4 → Thermal floor** from 38 to 50. The slider sets the minimum thermal palette level from 12 to 84 out of 255. It leaves night vision unchanged. Practice targets now have a stronger highlight in Blood Test Range.

Inspect N-01 with and without Q4, N-02, N-03 and N-04. Rotate and zoom, then open a regular item. Check the chin, shoulders and pelvic panels on a PMC and N.O.C. operators with weapons raised. Test both Q4 modes while moving in Blood Test Range. Metering now samples a private copy without inserting an image effect. If a render texture is unavailable, the manual level applies. Expect a dark thermal backdrop and light targets. If the EFT ramp is already reversed, disable **F12 → NOCTURNE → Q4 → Reverse thermal ramp**. Choose one archive.

| Your setup | Download one archive |
| --- | --- |
| New installation, older releases or missing files | `Nocturne-1.0.0-SPT-4.1.x.zip` |
| Any working copy of **1.0.0** | `Nocturne-1.0.0-SPT-4.1.x.zip` |

1. Close the game and server. Back up your profiles, Nocturne Models folder and Twisted adjustments outside the game folder. Save any custom voice files before using the full download.
2. Extract the archive beside `EscapeFromTarkov.exe`. Merge folders and replace existing files. Both DLLs must be at version **1.0.0**.
3. Start the server, then the client. Press **Insert** in the menu or in a raid. Changes take effect when you select **Apply**.

## Get the full kit

Outside a raid, press **Insert** and select **Get full NOCTURNE kit** below the sidebar tabs. The button works immediately. Claim the equipment from the system message within seven days. You can collect it in several trips if your stash is full.

- The parcel contains an N-01 helmet with five inserts, N-02 armor with 15 plates and 15 liners, the N-03 rig, N-04 pack and separate Q4 goggles.
- After a delivery, the mod checks the jacket and trousers against the active PMC, saved SPT profile and selectable clothing. To check a previous delivery, open **Insert → Check uniform** outside a raid. The check never sends equipment or equips the clothes. Select the pieces under **Character → Overall**.
- A plus means the item is available for selection, a dash means it is missing, and a question mark means the check is pending or unavailable. Read the status line for disk confirmation. If the check reports a mismatch, reopen Overall and look for `NOCTURNE / wardrobe confirmed` in `BepInEx/LogOutput.log`. The profile, disk and selectable masks use 1 for the jacket, 2 for trousers and 3 for both. A disk value of -1 means no confirmed disk read.
- The check can restore previous unlocks from the current character's save, `closet-<PMC ID>.txt` or the original system delivery message. A single clothing voucher grants only its own piece. Keep the receipt files when updating.
- The server uses your SPT session to find the profile. The button locks while sending and for two seconds after the reply. After a 20-second timeout, check Messages first. A manual retry in the same session reuses the request ID. If the server has not loaded your profile yet, try again from the main menu.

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
| Reserve | 30 |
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

### Q4 Midnight

Fit Q4 to the helmet and press the game's night vision key in a raid or while walking around the hideout in first person. Press it again to raise the goggles. The overhead hideout view has no effect. Existing Q4 units keep their item ID.

Lower Q4 with **N**. Press **Left Ctrl + N** to switch between the main channel and green night vision. Raising the goggles or opening inventory preserves the choice. A new session starts in the main channel.

**Insert → Q4 Fusion** shows the selected shortcut. If EFT uses Left Ctrl + N, the mod tries **Left Alt + N**. Both shortcuts stay untouched if both are bound. Other mods may read keys outside EFT. For those conflicts, try **F12 → NOCTURNE → Q4 → Prefer Alt**. The mod never edits EFT's controls.

The default **F12 → Q4 → Fusion** and **IR fusion** combination uses monochrome night vision, visible target highlights and a rangefinder. It retains beams rendered in the game's night vision channel. Surface temperatures are unavailable in this mode. Turn **IR fusion** off to use native T-7 White Hot thermal imaging. The thermal channel may omit IR beams. Adaptive gain and exposure limits reduce glare.

**Fusion** adds highlights, frames and distance labels for living characters. Turning it off leaves the selected channel active. Disable IR fusion separately to select native thermal imaging. Highlights soften behind glass, blur further behind fabric and disappear behind solid cover. Visibility depends on loaded actors and game colliders. The default range is 1,200 m. Adjust the ray budget under Performance if needed.

Check `BepInEx/LogOutput.log` for `NOCTURNE / Q4 IR fusion`, `Q4 WhiteHot` or `Q4 NVG` to identify the active channel.

### Range and custom gear

In Blood Test Range, equip a helmet with Q4, enter first person and enable **Fusion**. Lower the goggles with **N**, then use the shortcut shown in **Insert → Q4 Fusion**. Green night vision has no frames. In thermal mode, check both visible dummies for white silhouettes, frames and distance labels. Move a solid wall in front of them and remove it again.

- In the hideout, Q4 also checks body colliders and skinned humanoid rigs outside the player list. Raids use the living player list. For two unobstructed figures an example log entry is `Q4 range / Fusion=True candidates=2 visible=2`. Counts are logged on change.
- `WhiteHot` uses EFT's thermal pass. If a custom hideout camera lacks an initialized thermal pass, `range assist` combines monochrome night vision with visible body highlights and distance labels. It cannot show surface temperatures. Q4 returns to native thermal when the pass becomes available.
- Look for `NOC / models ready 29` at startup. The Standard shader should report `albedo=True normal=True finish=True`. Custom gear and suits use the meshes from `Assets/nocturne.geo`. Stock items keep their original appearance. Use the full archive if gear files are missing or fail integrity checks. Existing kits do not need to be issued again.

## Flea market

Search for **NOCTURNE** after unlocking the flea market. Look for **N-TOP** and **N-LEG** under Info items. Buy one voucher to unlock the corresponding clothing piece permanently. Reopen the character screen if the wardrobe needs a refresh. The server rejects duplicate purchases.

SPT generates up to three rouble listings for each of 45 items. Each offer draws a price between **1.4322× and 1.8659×** the rouble value in `SPT_Runtime/user/mods/Nocturne/prices.json`. The default range is ₽4,583,040–5,970,880 for the jacket and ₽4,296,600–5,597,700 for the trousers. Ammunition prices are per round. N-01 and N-02 come with all inserts. Look for spares under Gear components. BLACK CLEARANCE remains a commander's trophy. Direct shop prices and loyalty requirements stay unchanged.

Check the Flea line in `SPT_Runtime/user/mods/Nocturne/Diagnostics/server.txt` for the number of templates and active listings after startup.

## Twisted Weapmod

**Insert → Twisted Weapmod → Apply** enables a second right-click action on weapons you own. Choose **Twisted Weapmod** to open EFT’s own preset editor. The regular **Edit preset** action keeps its normal filters.

Long part lists fit in up to eight columns and five rows. Hover over the list and scroll the wheel to move one row at a time, or drag the scrollbar on the right. When removal is available, **Empty** stays above the list. The counter shows the visible range and total. Opening another slot starts at the top.

Click **Part name** above the grid to filter by the full name or short label in the current game language. Enter words in any order. Search ignores case, so `pmag d60` finds `PMAG D-60`. Select **×** to restore the full list and your previous scroll position. Changing slots clears the search. Lists that fit in a single row retain the stock EFT layout.

Pick a real attachment point on the weapon or a mounted part. The expanded list matches the socket type across weapon families, including registered third-party attachments. A stock fits stock sockets and a launcher requires a launcher socket. Unrecognized sockets retain their native filters. The editor keeps EFT’s preview, parts list, assembly and purchase flow. You still need the physical parts to assemble the weapon. There are no built-in example builds.

**Ammunition follows the loaded magazine.** A live round already in the chamber fires first. After that, the magazine supplies the next cartridge, even if the barrel was designed for another caliber. An empty magazine supplies nothing. The native editor does not generate extra rounds or duplicate shots.

**Experimental workshop** is a separate button under **Insert → Twisted Weapmod**. It supports free placement on contact surfaces, personal blueprints and virtual parts. The separate editor's virtual changes only take effect when you explicitly apply them. Opening the native Twisted editor for the same weapon selects the physical build again. Existing blueprint files stay on disk.

EFT still controls screen availability, locked slots, animations and how many devices can be active. A selectable attachment can require an adapter for its custom behavior. Multiple independent launchers and every third-party script have not been verified in live play. Start with a spare weapon and a backed-up profile. Remove nonstandard combinations before disabling Twisted or uninstalling.

## Name a weapon in SPT

1. Enable Twisted Weapmod. Right-click a weapon you own in the stash and choose **Twisted Weapmod**. Save any alignment adjustments and assemble the gun. Its installed parts must match the editor preview.
2. Select **Model name** below the controls on the left. Enter a unique name of up to 36 characters and select **Register in SPT**. Letters, digits and spaces work. Wait for confirmation in the panel.
3. Wait for **Saved** and the new name. The client refreshes the editor and stash. The server stores the model in `SPT_Runtime/user/mods/Nocturne/Models`, updates the live catalog and profile, and stocks the flea market. Only installation of the two DLLs requires a restart. Look for `[NOCTURNE] Live model` in the server log.
4. To rename the model, reopen it with the same parts and edit the name. The template ID and existing offers stay in place. Refresh any market search that was already open. Immediate UI updates apply to the client that submitted the request.

### Caliber and replacement magazines

Fit your preferred magazine before registering a model. If the magazine supports several calibers, load a cartridge of your chosen caliber first. SPT records the caliber, magazine template, compatible magazines and ammunition in the model file. Removing the magazine preserves that caliber. A chambered round still fires first. Flea purchases include no ammunition.

- On the first server start after installation, NOCTURNE reads existing models. If a magazine was part of the saved build, the server restores its feed settings even when the physical weapon is currently empty. Keep both **Models** and **Twisted**. The server log shows the caliber, magazine ID and compatible template count beside the model name.
- Twisted uses cartridge filters in the SPT database to find magazines that accept the selected caliber, including third-party magazines. It rebuilds the list on startup and registration. If a mod supplies no cartridge data, only the original magazine type is retained. For an empty multi-caliber magazine the server prefers the previously saved caliber, then the donor caliber, then the most common allowed caliber.
- Spares inherit the adjustment at the same socket and adapter path. An explicit offset for a specific magazine type on this weapon takes priority, including an explicit zero. Different meshes may still require fine-tuning.
- To update the fit on flea copies, reinstall the original magazine type and other parts, save the fit and register the model again. Reloading during play leaves the listed assembly unchanged.

If the profile write fails, retry on the same gun. If the panel reports deferred listings, wait for the next restock. For a client refresh error, look for `Twisted / live` in `BepInEx/LogOutput.log`.

Fitted weapon thumbnails now use EFT's requested pixel dimensions. A new thumbnail key bypasses stale fitted sprites without clearing the entire icon cache.

The server creates a separate template with a full name, a short name, a handbook entry and a default preset. Every profile on this server can see the model. The selected weapon keeps its instance ID, position, wear and installed parts. Other factory weapons keep their original names. Renaming a registered model with its original parts updates the name on all copies of that model.

Saving a personal EFT build still works separately. Old presets keep their own titles. Each new model inherits its category and base price. NPC sellers list the named build on the flea market. Trader inventories stay unchanged. Quests and filters that require the exact factory template ID may reject a named weapon.

**Back up together** `SPT_Runtime/user/profiles`, `SPT_Runtime/user/mods/Nocturne/Models` and `BepInEx/config/Nocturne/Twisted`. The latter contains `model-alignment.tsv` for future copies. Keep the mods that supply the gun and its parts installed. Before uninstalling NOCTURNE, use the included recovery tool with the Models directory still in place. It restores the source template in a clean profile copy and stops on unrecognized model references.

### Buy a copy of your build

After saving, search the flea market for the **model name**. Models registered in the previous update are picked up automatically. A personal EFT preset alone does not create a listing. Register the model once using the steps above.

- Each listing contains one factory-condition weapon with its installed attachments, including the magazine if fitted. Ammo and container contents are excluded. The normal SPT payment flow applies.
- NOCTURNE targets up to three NPC offers per model, subject to SPT stock limits. Sold offers are replaced on the next dynamic market batch. The usual flea unlock rules still apply.
- The rouble price is **1.4322–1.8659 times** the combined value of the receiver and every installed part. Each value comes from the handbook, with the SPT price table as a fallback. Parts with no price in either table contribute zero.
- With Twisted enabled, a new copy uses the registered alignment in `model-alignment.tsv` on this computer. Keep this file even if you lose the gun. To revise the fit for future purchases, save the adjustments and register the same model again under the same name with the same parts. Local adjustments to an individual copy take precedence.
- If a part comes from a missing mod, the server skips the listing. Restore that mod and restart the server. Check the server log for the model name and price range.

## Manual alignment in Twisted

1. Open **Twisted Weapmod** on a weapon you own. Hover over an occupied slot and click the four-arrow handle beside its card, or **Alt-click** the occupied slot.
2. **Part** moves the selected part and its children. **Weapon** moves the assembly relative to the hands. Pistol grips, foregrips and CQR stocks start in Weapon mode. Hand animation stays under EFT control.
3. The four arrows follow the screen. Click for 0.5 mm or hold **Shift** for 0.1 mm. Hold a mouse button on an arrow for continuous movement and release to stop. Rotate the model to adjust depth. For a one-piece CQR stock, position its grip against the receiver in Part mode before adjusting the whole assembly.
4. Click **Save** on the pad before changing slots or assembling the weapon. This stores both adjustments. **×** cancels the draft. Press **0**, then **Save**, to clear the active mode. Assemble or buy the items through EFT as usual.

The settings live in `BepInEx/config/Nocturne/Twisted/alignment.tsv`. Part adjustments use the individual weapon ID and the exact slot and template chain. Whole-weapon offsets also depend on the stock and grips. Reinstalling a combination on the same weapon restores its adjustment. Keep `Twisted/native.txt` as well when moving your settings.

### Rebuild a lost weapon

Save the adjustments on the arrow pad, then save a personal build in the EFT editor. For builds made before this update, save the preset once with the fitted weapon selected. **Save as** also works. The pad updates a selected personal preset when its slot layout matches the current build exactly.

Open Twisted on another copy of the weapon, then open that preset. The preview shows its adjustments. Use **Find parts** to buy missing items and go back to Twisted. Assembly applies the saved offsets to the new weapon once it succeeds. Deleting the preset leaves assembled weapons unchanged.

Back up `BepInEx/config/Nocturne/Twisted/preset-alignment.tsv` with the profile. It stores fit data locally by preset ID. An exported EFT parts list alone does not include that file.

These visual offsets require Twisted to be enabled. They target the editor, 3D inspection and the local weapon in hand. Large offsets can cause a visual mismatch with sights, muzzle effects or reloads because the mod leaves hand animation and firing logic alone. Stash thumbnails use the saved part offsets and a separate cache key. The whole-weapon offset relative to the hands is omitted to keep the silhouette centered. There is no need to clear the entire icon cache.

## Compatibility and support

- **SPT 4.1.x.** Fika clients retain gear visuals only. The UI follows the game language, with Russian and English available. Radio announcements are in Russian.
- **Validation.** The client compiled against 4.1.0–4.1.7 references. Server tests used Core 4.1.0. The [test record](QA.txt) covers simulated raids, workshop builds, inventory art and synthetic profiles. Live raids, trader checkout, frame rates and combined SAIN/MOAR loadouts still need in-game testing.
- **Diagnostics.** Save a report in **Insert → Performance**. Open `Tools/Nocturne/Nocturne-1.0.0-Report.html` locally and load the reports from `BepInEx/config/Nocturne/Diagnostics`. Server checks are in `SPT_Runtime/user/mods/Nocturne/Diagnostics/server.txt`.
- **Bug reports.** [Open an issue](https://github.com/norkxxx/Nocturne/issues/new) with your SPT version, map, installed mods, steps to reproduce and the relevant log excerpt. Remove personal paths and account identifiers before posting.

## Safe removal

Back up your profiles first. Restoring a pre-installation backup and removing both Nocturne folders rolls back later progress. To keep progress, switch to stock clothing, empty custom containers and remove N.O.C. inserts from other carriers. Review insurance and mail. Close the client and server, run `Tools/Nocturne/check.cmd`, resolve outstanding references, then run `copy.cmd`. Test the cleaned copy in a separate installation before switching over. See the [removal guide](README-EN.md#removing-the-mod).

## Build from source

For the complete development tree, including large binary assets, extract the [source archive with Blender scene](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-source-Blender.zip). A Git clone includes the baked assets. The editable Blender scene is in the source ZIP. With the .NET 10 SDK and a local SPT 4.1.x installation, run the following from the source root in PowerShell.

```powershell
./Build.ps1 -SPT 'D:\SPT'
```

The script verifies the pinned reference, builds the client and server, runs the test suites and writes the package to `release/`. The [art guide](Art/Release/README.md) covers the inventory renderer and teaser.

[Media kit](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/Nocturne-1.0.0-Media.zip) · [SHA-256 checksums](https://github.com/norkxxx/Nocturne/releases/download/v1.0.0/SHA256SUMS.txt)

*The images and teaser show studio renders of the mod’s models and UI previews. They were produced outside a live raid.*
