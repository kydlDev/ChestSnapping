How do I fine-tune where the snap points of one chest sit?

Open the KY hub (F6), go to ChestSnapping and open the **Adjustments** tab. Pick a known chest from the list, or type any prefab name, and press **Add prefab**: the chest gets its own block at once (open it with its name button). Prefabs are listed one under the other with a line between them. Each block has number boxes you can type in:

- **Shift X / Y / Z** moves all 14 points together.
- **Grow X / Y / Z** makes the snap box bigger (positive) or smaller (negative) on that axis, in metres added to its half-size.
- **Point 1 ... Point 14**, each with an X / Y / Z offset, move one single point (the numbers follow the Q / E order).

Distances are metres along the chest's own axes (+X right, +Y up, +Z front); `.` is the decimal separator. A change applies at once to the chests in the world. **Remove** takes the prefab and its numbers away again. `[General] Enable Offsets` switches all adjustments off.

The same numbers are in the config file as one section per prefab, `[Adjust: <prefab>]`, and `[Offsets] AdjustedPrefabs` lists the prefabs (comma separated). You can type a name into that list in the F1 manager, in Gale or in the file, and its section and its block appear while the game runs.
