# Chest Snapping

Lets chests and other containers use Valheim's built-in snap system, the same way walls and floors do.

While placing a chest, press **Q / E** to cycle through its 14 snap points (corners and face centers). The normal message in the middle of the screen shows which one is active (for example `Snapping: Bottom Front Left`). Nothing about input or messages is re-implemented: vanilla already does the cycling and the message for any piece that has snap points. This mod just gives chests snap points.

Client-side only. Other players and servers do not need it (if they do have it, the versions must match).

## Install

Requires BepInEx (BepInExPack_Valheim) and KydlCore 1.2.3 or newer. A mod manager such as Gale installs them for you.

## How to use it

Pick a point on the chest you are holding (for example *Bottom Back Right*), aim near a snap point on another piece (another chest's corner or face center, or a wall / floor corner), and it locks on. Points sit on the chest's real box, so chests snap flush against each other. Rotation still matters: match the other chest's rotation so the faces line up (with `AlignRotation` on, a chest snapped to another chest takes over its rotation).

**Stacking without planks:** with `Enable Stacking` (on by default) you can put a chest directly on top of another chest; the lower chest holds the upper one up.

Works with all vanilla chests, the wardrobe, the barrel and the pots. Modded chests can be added in the config, and other mods can register their chests through a small API. The FAQ on the mod page covers the snap point order, modded chests, fine-tuning the points, stacking and bug reports.

## Configuration

`BepInEx/config/com.kydldev.ChestSnapping.cfg`, or the **Settings** tab of ChestSnapping in the KY hub (**F6**, KydlCore). Changes apply right away to chests that are already built.

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Switches the whole mod on / off while playing |
| General | Enable Prefabs | true | Chests get snap points (off removes them) |
| General | Enable Offsets | true | Apply the per-prefab adjustments (the `Offsets - <prefab>` sections) |
| General | Enable Stacking | true | Place a chest on top of another chest without a plank in between |
| Prefabs | ExtraPrefabs | (empty) | Extra chest prefab names that get snap points |
| Prefabs | ExcludedPrefabs | (empty) | Prefab names that never get snap points |
| Prefabs | AutoDetectContainers | false | Every buildable container gets snap points |
| Prefabs | SnapRange | 1.0 | How close (m) two snap points must be before they lock on |
| Prefabs | AlignRotation | true | A chest snapped to another chest takes over its rotation |
| Prefabs | VisibleBounds | true | Measure the chest box from the visible model too, not only the colliders |
| Prefabs | Global Visible Bounds | true | On: every chest follows VisibleBounds. Off: each prefab in the F6 Offsets tab uses its own **Visible Bounds** checkbox, every other chest uses VisibleBounds |
| Offsets | AdjustedPrefabs | (empty) | The prefabs you adjust (comma separated). Each one gets a section `Offsets - <prefab>` with Shift, Grow and 14 point offsets (X / Y / Z each); add them in the F6 Offsets tab |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |

## Multiplayer

Nothing is synced: snap points are a local help while you place a piece, and the placed chest is a normal vanilla piece.

## Help

Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log` to your report. See [CHANGELOG.md](CHANGELOG.md) for what changed in each version.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
