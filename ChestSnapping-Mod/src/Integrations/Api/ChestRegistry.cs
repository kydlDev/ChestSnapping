// ChestRegistry.cs - Public API for other mods: make their storage chests known to ChestSnapping, ...

using System;
using System.Collections.Generic;
using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Integrations.Api;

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
public static class ChestRegistry
{
    /// <summary>Increases when a method is added or changes meaning, so a caller can check what it talks to.</summary>
    public static readonly int ApiVersion = 1;

    private static readonly object Gate = new();
    private static readonly HashSet<string> Registered = new(StringComparer.OrdinalIgnoreCase);
    private static volatile bool _refreshPending;

    /// <summary>Makes a chest prefab known to ChestSnapping.</summary>
    /// <param name="prefabName">The prefab name of the chest piece (no "(Clone)").</param>
    /// <returns>True when the prefab is registered afterwards.</returns>
    public static bool RegisterChest(string prefabName)
    {
        bool blank = string.IsNullOrWhiteSpace(prefabName);
        if (blank)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ChestRegistry.RegisterChest: returns {!blank} (blank name) - inputs " +
                    $"(prefabName={prefabName})");
            }

            return !blank;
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

        ModLog.Verbose("ChestRegistry: RegisterChest " + name + " -> " + registered);
        return registered;
    }

    /// <summary>
    ///     Takes a chest prefab back out (a prefab of the built-in list or the user's ExtraPrefabs stays).
    /// </summary>
    /// <param name="prefabName">The prefab name given to RegisterChest.</param>
    /// <returns>True when the prefab is no longer registered through the API.</returns>
    public static bool UnregisterChest(string prefabName)
    {
        bool blank = string.IsNullOrWhiteSpace(prefabName);
        if (blank)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ChestRegistry.UnregisterChest: returns {blank} (a blank name is never registered) - inputs " +
                    $"(prefabName={prefabName})");
            }

            return blank;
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

        ModLog.Verbose("ChestRegistry: UnregisterChest " + name + " -> " + gone);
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
            ModLog.Every("ChestRegistry.IsChest", RuleLog.StatusSeconds, $"ChestRegistry.IsChest(chest={chest})");
        }

        bool isChest = chest != null && ChestIdentity.IsChest(chest);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestRegistry.IsChest:69", RuleLog.StatusSeconds,
                $"ChestRegistry.IsChest: returns {isChest}");
        }

        return isChest;
    }

    /// <summary>Is stacking chests on chests on right now ([General] Enable Mod and [Stacking] Enable)?</summary>
    /// <returns>True when stacking is active.</returns>
    public static bool IsStackingOn()
    {
        bool stackingOn = ModSettings.StackingOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestRegistry.IsStackingOn: returns {stackingOn}");
        }

        return stackingOn;
    }

    internal static bool Contains(string prefabName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestRegistry.Contains", RuleLog.StatusSeconds,
                $"ChestRegistry.Contains(prefabName={prefabName})");
        }

        lock (Gate)
        {
            bool registered = Registered.Contains(prefabName);
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestRegistry.Contains:83", RuleLog.StatusSeconds,
                    $"ChestRegistry.Contains: returns {registered}");
            }

            return registered;
        }
    }

    /// <summary>
    ///     True once after the registrations changed; the plugin then refreshes the loaded chests on the main thread.
    /// </summary>
    internal static bool TakeRefreshRequest()
    {
        bool pending = _refreshPending;
        _refreshPending = false;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestRegistry.TakeRefreshRequest:92", RuleLog.StatusSeconds,
                $"ChestRegistry.TakeRefreshRequest: returns {pending}");
        }

        return pending;
    }
}
