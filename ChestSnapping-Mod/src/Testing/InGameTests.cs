// InGameTests.cs - In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it ...

using System.Linq;
using ChestSnapping.Configuration;
using ChestSnapping.Features.Snapping.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`). Startup_* run when the main menu is reached; World_* run 5 s after a world is loaded. Each
///     returns "PASS: ..." / "FAIL: ..." / "SKIP: ..." with the numbers that decided it. Read-only: nothing is changed.
/// </summary>
internal static class InGameTests
{
    internal static string Startup_ConfigBound()
    {
        if (ModSettings.EnableMod == null || ModSettings.DebugLog == null)
        {
            return "FAIL: ModSettings.Bind did not run (EnableMod / DebugLog null)";
        }

        string r = ModSettings.On
            ? "PASS: EnableMod on, snapping " + ModSettings.PrefabsOn + ", adjustments " + ModSettings.OffsetsOn +
              ", debug log " + ModSettings.DebugLog.Value
            : "SKIP: EnableMod is off in the config";
        ModLog.Verbose("InGameTests: Startup_ConfigBound -> " + r);
        return r;
    }

    internal static string World_DefaultChestsExist()
    {
        if (ZNetScene.instance == null)
        {
            return "SKIP: no world";
        }

        var missing = PrefabSets.DefaultPrefabs.Where(n => ZNetScene.instance.GetPrefab(n) == null).ToList();
        string r = missing.Count == 0
            ? "PASS: all " + PrefabSets.DefaultPrefabs.Length + " built-in chest prefabs exist"
            : "FAIL: missing built-in chest prefab(s): " + string.Join(", ", missing.ToArray()) +
              " (update DefaultPrefabs)";
        ModLog.Verbose("InGameTests: World_DefaultChestsExist -> " + r);
        return r;
    }

    internal static string World_SnapPointsOnWoodChest()
    {
        if (ZNetScene.instance == null)
        {
            return "SKIP: no world";
        }

        if (!ModSettings.PrefabsOn)
        {
            return "SKIP: snap points are switched off";
        }

        GameObject chest = ZNetScene.instance.GetPrefab("piece_chest_wood");
        if (chest == null)
        {
            return "SKIP: piece_chest_wood not loaded";
        }

        Bounds b;
        string r = ChestSnapPoints.TryGetLocalBounds(chest.transform, out b)
            ? "PASS: wood chest box " + b.size + " has " + SnapLayout.Points.Length + " snap points to place"
            : "FAIL: no colliders or meshes on piece_chest_wood";
        ModLog.Verbose("InGameTests: World_SnapPointsOnWoodChest -> " + r);
        return r;
    }
}
