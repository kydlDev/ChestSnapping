How do I make the chest of my own mod snap and stack?

Call `ChestSnappingApi.RegisterChest("YourPrefabName")` (public static class, namespace `ChestSnapping`; `UnregisterChest`, `IsChest(GameObject)`, `IsStackingOn()` and `ApiVersion` are there too). No reference is needed: `Type.GetType("ChestSnapping.ChestSnappingApi, ChestSnapping")?.GetMethod("RegisterChest")?.Invoke(null, new object[] { "YourPrefabName" })`. Registering before ChestSnapping loads works. The player's `ExcludedPrefabs` and the Enable switches still decide.
