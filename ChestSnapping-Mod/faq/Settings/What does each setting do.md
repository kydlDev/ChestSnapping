What does each setting do?

Press **F6** to change them in the game. The names below are the ones in the config file.

**DebugLog**

| Setting | Default | What it does |
|---|---|---|
| Enable | false | Writes detailed lines to the BepInEx log (for bug reports). Leave off for normal play. |

**General**

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Switches the whole mod on or off while playing. Off removes the snap points from every chest. |
| Enable Prefabs | true | Give chests snap points so they take part in Valheim's snap system (Q / E while placing). Off removes the snap points. |
| Enable Offsets | true | Apply the per-prefab adjustments (the Offsets - <prefab> sections) to where the snap points sit. Off uses the measured chest box as it is. |
| Enable Stacking | true | Lets you place a chest on top of (or next to) another chest without a plank or floor in between. Vanilla refuses it because chests do not count as a building support. Works for the chests of [Prefabs] (built-in, ExtraPrefabs, auto-detected). Off: vanilla behaviour. |

**Offsets**

| Setting | Default | What it does |
|---|---|---|
| AdjustedPrefabs | empty | The prefabs whose snap points you adjust, separated by commas (for example: piece_chest_wood, MyMod_Crate). Each prefab in this list gets its own section 'Offsets - <prefab>' in this file and its own block in the F6 'Offsets' tab, with Shift (moves all points together), Grow (makes the snap box bigger or smaller) and one X / Y / Z offset for each of the 14 snap points. All distances are in metres along the chest's own axes (+X right, +Y up, +Z front); '.' is always the decimal separator. Add a prefab in the F6 tab, or type its name here; removing a name removes its section. |
| PrefabAdjustments | empty | Single-line adjustments (prefab: shift=x,y,z grow=x,y,z p5=x,y,z; next prefab ...). Moved into the per-prefab sections when the game starts. |

**Prefabs**

| Setting | Default | What it does |
|---|---|---|
| ExtraPrefabs | empty | Comma-separated prefab names of additional chests/containers that should get snap points (modded chests, or vanilla chests added in a future update). Example: piece_chest_custom, MyMod_BigCrate. Add a name here, then check the chest snaps in game. |
| ExcludedPrefabs | empty | Comma-separated prefab names that should NOT get snap points, even if they are in the built-in list or matched by AutoDetectContainers. |
| AutoDetectContainers | false | If true, every buildable piece that has a Container component on its root object (and is not a ship or cart) automatically gets snap points. Handy for modded chests, but may also catch things you do not consider a chest - use ExcludedPrefabs to opt those out. |
| SnapRange | 1 | How close (metres) a snap point of the chest you hold has to be to a snap point of another piece before it locks on. Vanilla uses 0.5 for everything, which makes chests hard to snap; 1.0 finds the point sooner. Only applies to chests (snap points on). |
| AlignRotation | true | A chest that snaps to another chest takes over that chest's rotation (keeping the quarter turns you chose), so chests that only touch along an edge or a face are not refused for overlapping by a few degrees. Off: you rotate it yourself like in vanilla. |
| VisibleBounds | true | Measure the chest box from its colliders AND its closed, visible meshes (not the open lid), because some chests (for example the Grausten chest) have a collider much smaller than what you see, so chests overlapped. Off: colliders only, like version 1. Which chests follow this: see Global Visible Bounds. |
| Global Visible Bounds | true | On: every chest follows the VisibleBounds setting above. Off: each prefab with an 'Offsets - <prefab>' section uses its own 'Visible Bounds' entry (F6 > Offsets), and every other chest uses VisibleBounds. So with this off and VisibleBounds off, only the prefabs you switched on measure their visible meshes. |
