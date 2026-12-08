// SnapRangePatch.cs - Player.FindClosestSnapPoints(ghost, maxSnapDistance, ...) is called with a fixed ...

using System.Collections.Generic;
using ChestSnapping.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping;

/// <summary>
///     Player.FindClosestSnapPoints(ghost, maxSnapDistance, ...) is called with a fixed 0.5 m. For a chest ghost the
///     distance becomes the [Prefabs] SnapRange (default 1 m) so the snap point is found earlier. Other pieces keep
///     0.5.
/// </summary>
[HarmonyPatch(typeof(Player), "FindClosestSnapPoints")]
internal static class SnapRangePatch
{
    internal static void Prefix(Transform ghost, ref float maxSnapDistance)
    {
        if (!ModSettings.PrefabsOn || ghost == null || !ChestSnapPoints.IsChest(ghost.gameObject))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapRangePatch.Prefix:17", RuleLog.StatusSeconds,
                    $"SnapRangePatch.Prefix: returns (line 24) - inputs (ghost={ghost}, " +
                    $"maxSnapDistance={maxSnapDistance})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapRangePatch.Prefix:28", RuleLog.StatusSeconds,
                        $"SnapRangePatch.Prefix: returns (line 28) - inputs (ghost={ghost}, " +
                        $"maxSnapDistance={maxSnapDistance})");
                }

                return;
            }
        }

        // A bigger range helps big chests find their snap point, but on a small piece (a 0.8 m pot) 1 m reaches the
        // snap points of the neighbour's neighbour, so the ghost jumps to the wrong one: the range never exceeds 0.6
        // times the piece's longest side.
        float range = Mathf.Max(maxSnapDistance,
            Mathf.Min(ModSettings.SnapRange.Value, SnapSize.Of(ghost.gameObject) * 0.6f));
        if (range <= maxSnapDistance)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapRangePatch.Prefix:22", RuleLog.StatusSeconds,
                    $"SnapRangePatch.Prefix: returns (line 41) - inputs (ghost={ghost}, " +
                    $"maxSnapDistance={maxSnapDistance})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapRangePatch.Prefix:45", RuleLog.StatusSeconds,
                        $"SnapRangePatch.Prefix: returns (line 45) - inputs (ghost={ghost}, " +
                        $"maxSnapDistance={maxSnapDistance})");
                }

                return;
            }
        }

        ModLog.Verbose("SnapRangePatch: " + ChestSnapPoints.GetPrefabName(ghost.gameObject) + " snap range " +
                       maxSnapDistance + " -> " + range);
        maxSnapDistance = range;
    }
}

/// <summary>Longest horizontal side (m) of a chest prefab's box, measured once per prefab name.</summary>
internal static class SnapSize
{
    private static readonly Dictionary<string, float> Cache = new();

    internal static float Of(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapSize.Of", RuleLog.StatusSeconds, $"SnapSize.Of(go={go})");
        }

        string name = ChestSnapPoints.GetPrefabName(go);
        float size;
        if (Cache.TryGetValue(name, out size))
        {
            float returnedAt39 = size;
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapSize.Of:73", RuleLog.StatusSeconds, $"SnapSize.Of: returns {returnedAt39} (line 73)");
            }

            return returnedAt39;
        }

        Bounds bounds;
        size = ChestSnapPoints.TryGetLocalBounds(go.transform, out bounds)
            ? Mathf.Max(bounds.size.x, bounds.size.z)
            : float.MaxValue;
        Cache[name] = size;
        {
            float returnedAt44 = size;
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapSize.Of:88", RuleLog.StatusSeconds, $"SnapSize.Of: returns {returnedAt44} (line 88)");
            }

            return returnedAt44;
        }
    }
}
