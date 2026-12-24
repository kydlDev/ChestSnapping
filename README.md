# Chest Snapping

Chests snap together like walls and floors do. While you place a chest, press **Q / E** to choose one of its 14 snap points (corners and the middle of each side); the message in the middle of the screen shows which one is active.

## Features
- Works with every vanilla chest, the wardrobe, the barrel and the pots. Modded chests can be added in the settings.
- **Flush:** the points sit on the real box of the chest, and a chest takes over the rotation of the chest it snaps to.
- **Stack without planks:** put a chest straight on top of another one.
- **Fine-tune in game:** move and resize the snap points of any chest in the F6 menu.

## How to use it
Choose a point on the chest in your hand, aim near a snap point of another chest, wall or floor, and it locks on.

## Settings
Press **F6** and pick Chest Snapping, or edit `BepInEx/config/com.kydldev.ChestSnapping.cfg`. Changes also apply to chests that are already built.

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | The whole mod |
| Enable Prefabs | true | Chests get snap points |
| Enable Offsets | true | Use your own adjustments of the points |
| Enable Stacking | true | Chest on chest without a plank |
| ExtraPrefabs, ExcludedPrefabs | empty | Prefab names that also get snap points, or never do |
| AutoDetectContainers | false | Every container you can build gets snap points |
| SnapRange | 1.0 | How close two points must be to lock on, in metres |
| AlignRotation | true | Take over the rotation of the other chest |
| VisibleBounds, Global Visible Bounds | true | Measure the visible model too, for all chests or per chest |
| DebugLog / Enable | false | Detailed log lines for bug reports |

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Only you need it, together with KydlCore, on any server. A placed chest is a normal chest. If the server has the mod too, both need the same version.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
