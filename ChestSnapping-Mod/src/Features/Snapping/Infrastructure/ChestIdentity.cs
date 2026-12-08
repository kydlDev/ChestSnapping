// ChestIdentity.cs - Which GameObjects are chests the mod knows, and under which prefab name.

using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Domain;
using ChestSnapping.Integrations.Api;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Snapping.Infrastructure;

/// <summary>Tells which objects are chests (built-in, extra list, API or auto-detected) and their names.</summary>
internal static class ChestIdentity
{
    /// <summary>Should this object (prefab asset or instance) get snap points under the current config?</summary>
    internal static bool Wants(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.Wants", RuleLog.StatusSeconds, $"ChestIdentity.Wants(go={go})");
        }

        bool wanted = Source(go) != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.Wants:68", RuleLog.StatusSeconds,
                $"ChestIdentity.Wants: returns {wanted}");
        }

        return wanted;
    }

    /// <summary>"default", "extra", "auto" or null (= no snap points).</summary>
    internal static string Source(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.Source", RuleLog.StatusSeconds, $"ChestIdentity.Source(go={go})");
        }

        string source = ModSettings.PrefabsOn ? Kind(go) : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.Source:75", RuleLog.StatusSeconds,
                $"ChestIdentity.Source: returns {source}");
        }

        return source;
    }

    /// <summary>
    ///     Is this a chest the mod knows (built-in, extra list or auto-detected), whatever the feature switches say?
    ///     Used by stacking.
    /// </summary>
    internal static bool IsChest(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.IsChest", RuleLog.StatusSeconds, $"ChestIdentity.IsChest(go={go})");
        }

        bool isChest = Kind(go) != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.IsChest:82", RuleLog.StatusSeconds,
                $"ChestIdentity.IsChest: returns {isChest}");
        }

        return isChest;
    }

    /// <summary>
    ///     "default", "extra", "api" (registered by another mod), "auto" or null, from the prefab lists only (no
    ///     feature switch).
    /// </summary>
    private static string Kind(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.Kind", RuleLog.StatusSeconds, $"ChestIdentity.Kind(go={go})");
        }

        string name = GetPrefabName(go);

        if (PrefabSets.Excluded.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestIdentity.Kind:170", RuleLog.StatusSeconds,
                    $"ChestIdentity.Kind: returns null - inputs (go={go})");
            }

            return null;
        }

        if (PrefabSets.ExtraSet.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestIdentity.Kind:181", RuleLog.StatusSeconds,
                    $"ChestIdentity.Kind: returns \"extra\" - inputs (go={go})");
            }

            return "extra";
        }

        if (PrefabSets.Included.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestIdentity.Kind:192", RuleLog.StatusSeconds,
                    $"ChestIdentity.Kind: returns \"default\" - inputs (go={go})");
            }

            return "default";
        }

        if (ChestRegistry.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestIdentity.Kind:203", RuleLog.StatusSeconds,
                    $"ChestIdentity.Kind: returns \"api\" - inputs (go={go})");
            }

            return "api";
        }

        if (ModSettings.AutoDetectContainers.Value && IsPlainContainer(go))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestIdentity.Kind:214", RuleLog.StatusSeconds,
                    $"ChestIdentity.Kind: returns \"auto\" - inputs (go={go})");
            }

            return "auto";
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.Kind:224", RuleLog.StatusSeconds,
                $"ChestIdentity.Kind: returns null - inputs (go={go})");
        }

        return null;
    }

    /// <summary>A Container on the root that is not a ship/cart (those have containers too).</summary>
    internal static bool IsPlainContainer(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.IsPlainContainer", RuleLog.StatusSeconds,
                $"ChestIdentity.IsPlainContainer(go={go})");
        }

        return go.GetComponent<Container>() != null
               && go.GetComponent<Ship>() == null
               && go.GetComponent<Vagon>() == null;
    }

    internal static string GetPrefabName(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.GetPrefabName", RuleLog.StatusSeconds,
                $"ChestIdentity.GetPrefabName(go={go})");
        }

        string prefabName = PrefabNames.StripClone(go.name);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestIdentity.GetPrefabName:114", RuleLog.StatusSeconds,
                $"ChestIdentity.GetPrefabName: returns {prefabName}");
        }

        return prefabName;
    }
}
