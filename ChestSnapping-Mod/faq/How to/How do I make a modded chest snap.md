How do I give a modded chest snap points?

Add its prefab name to `[Prefabs] ExtraPrefabs` (comma-separated, not case-sensitive); chests that are already built update right away. Or turn on `[Prefabs] AutoDetectContainers`: every buildable piece with a container on it (ships and carts excluded) gets snap points, and `[Prefabs] ExcludedPrefabs` takes back anything it catches that you do not want.
