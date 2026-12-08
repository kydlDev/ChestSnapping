// ChestSnappingApi.cs - Public API for other mods: make their storage chests known to ChestSnapping, ...

using System;
using System.Collections.Generic;
using ChestSnapping.Core;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping;

/// <summary>
///     Public API for other mods: make their storage chests known to ChestSnapping, so they get snap points ([Prefabs]
///     Enable) and can be stacked on other chests ([Stacking] Enable). Both the user's [Prefabs] ExcludedPrefabs and
///     the switches still win. Soft dependency (no reference needed): call it by reflection, e.g.
///     Type.GetType("ChestSnapping.ChestSnappingApi, ChestSnapping")?.GetMethod("RegisterChest").Invoke(null, new
///     object[]
///     { "MyMod_Crate" });
///     Registering before ChestSnapping has loaded is fine (the names are kept). Call from the main thread (Awake /
///     game start).
/// </summary>
public static class ChestSnappingApi
{
    /// <summary>Increases when a method is added or changes meaning, so a caller can check what it talks to.</summary>
    public const int ApiVersion = 1;

    private static readonly object Gate = new();
    private static readonly HashSet<string> Registered = new(StringComparer.OrdinalIgnoreCase);
    private static volatile bool _refreshPending;

    /// <summary>Makes a chest prefab known to ChestSnapping.</summary>
    /// <param name="prefabName">The prefab name of the chest piece (no "(Clone)").</param>
    /// <returns>True when the prefab is registered afterwards.</returns>
    public static bool RegisterChest(string prefabName)
    {
        if (string.IsNullOrWhiteSpace(prefabName))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ChestSnappingApi.RegisterChest: returns false (line 38) - inputs (prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        $"ChestSnappingApi.RegisterChest: returns false (line 41) - inputs (prefabName={prefabName})");
                }

                return false;
            }
        }

        string name = prefabName.Trim();
        bool registered;
        lock (Gate)
        {
            if (Registered.Add(name))
            {
                _refreshPending = true;
            }

            registered = Registered.Contains(name);
        }

        ModLog.Verbose("ChestSnappingApi: RegisterChest " + name + " -> " + registered);
        return registered;
    }

    /// <summary>
    ///     Takes a chest prefab back out (a prefab of the built-in list or the user's ExtraPrefabs stays).
    /// </summary>
    /// <param name="prefabName">The prefab name given to RegisterChest.</param>
    /// <returns>True when the prefab is no longer registered through the API.</returns>
    public static bool UnregisterChest(string prefabName)
    {
        if (string.IsNullOrWhiteSpace(prefabName))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ChestSnappingApi.UnregisterChest: returns true (line 72) - inputs (prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        $"ChestSnappingApi.UnregisterChest: returns true (line 75) - inputs (prefabName={prefabName})");
                }

                return true;
            }
        }

        string name = prefabName.Trim();
        bool gone;
        lock (Gate)
        {
            if (Registered.Remove(name))
            {
                _refreshPending = true;
            }

            gone = !Registered.Contains(name);
        }

        ModLog.Verbose("ChestSnappingApi: UnregisterChest " + name + " -> " + gone);
        return gone;
    }

    /// <summary>
    ///     Does ChestSnapping treat this object as a chest (built-in, ExtraPrefabs, API, auto-detected; not excluded)?
    /// </summary>
    /// <param name="chest">A chest piece or prefab.</param>
    /// <returns>True when it is a known chest.</returns>
    public static bool IsChest(GameObject chest)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnappingApi.IsChest", RuleLog.StatusSeconds, $"ChestSnappingApi.IsChest(chest={chest})");
        }

        {
            bool returnedAt69 = chest != null && ChestSnapPoints.IsChest(chest);
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnappingApi.IsChest:69", RuleLog.StatusSeconds,
                    $"ChestSnappingApi.IsChest: returns {returnedAt69} (line 111)");
            }

            return returnedAt69;
        }
    }

    /// <summary>Is stacking chests on chests on right now ([General] Enable Mod and [Stacking] Enable)?</summary>
    /// <returns>True when stacking is active.</returns>
    public static bool IsStackingOn()
    {
        {
            bool returnedAt77 = ModSettings.StackingOn;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ChestSnappingApi.IsStackingOn: returns {returnedAt77} (line 126)");
            }

            return returnedAt77;
        }
    }

    internal static bool Contains(string prefabName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnappingApi.Contains", RuleLog.StatusSeconds,
                $"ChestSnappingApi.Contains(prefabName={prefabName})");
        }

        lock (Gate)
        {
            {
                bool returnedAt83 = Registered.Contains(prefabName);
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnappingApi.Contains:83", RuleLog.StatusSeconds,
                        $"ChestSnappingApi.Contains: returns {returnedAt83} (line 147)");
                }

                return returnedAt83;
            }
        }
    }

    /// <summary>
    ///     True once after the registrations changed; the plugin then refreshes the loaded chests on the main thread.
    /// </summary>
    internal static bool TakeRefreshRequest()
    {
        bool pending = _refreshPending;
        _refreshPending = false;
        {
            bool returnedAt92 = pending;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnappingApi.TakeRefreshRequest:92", RuleLog.StatusSeconds,
                    $"ChestSnappingApi.TakeRefreshRequest: returns {returnedAt92} (line 167)");
            }

            return returnedAt92;
        }
    }
}
