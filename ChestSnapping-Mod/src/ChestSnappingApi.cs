// ChestSnappingApi.cs - the public name other mods call by reflection; forwards to Integrations.Api.ChestRegistry.

using ChestSnapping.Core;
using ChestSnapping.Integrations.Api;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping;

/// <summary>
///     Public API for other mods, kept under the name "ChestSnapping.ChestSnappingApi" because they find it by
///     reflection (Type.GetType("ChestSnapping.ChestSnappingApi, ChestSnapping")). The one namespace exception of the
///     namespace = folder rule (D-006); every call goes straight to <see cref="ChestRegistry" />.
/// </summary>
public static class ChestSnappingApi
{
    /// <summary>The API version other mods can check.</summary>
    public static readonly int ApiVersion = ChestRegistry.ApiVersion;

    /// <summary>Makes a chest prefab known to ChestSnapping.</summary>
    /// <param name="prefabName">The chest prefab name.</param>
    /// <returns>True when the name was registered.</returns>
    public static bool RegisterChest(string prefabName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnappingApi.RegisterChest(prefabName={prefabName})");
        }

        bool registered = ChestRegistry.RegisterChest(prefabName);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnappingApi.RegisterChest: returns {registered}");
        }

        return registered;
    }

    /// <summary>Removes a chest prefab again.</summary>
    /// <param name="prefabName">The chest prefab name.</param>
    /// <returns>True when the name is no longer registered.</returns>
    public static bool UnregisterChest(string prefabName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnappingApi.UnregisterChest(prefabName={prefabName})");
        }

        bool gone = ChestRegistry.UnregisterChest(prefabName);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnappingApi.UnregisterChest: returns {gone}");
        }

        return gone;
    }

    /// <summary>Tells whether ChestSnapping treats a chest object as a chest.</summary>
    /// <param name="chest">The chest object.</param>
    /// <returns>True for a known chest.</returns>
    public static bool IsChest(GameObject chest)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnappingApi.IsChest(chest={chest})");
        }

        bool isChest = ChestRegistry.IsChest(chest);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnappingApi.IsChest: returns {isChest}");
        }

        return isChest;
    }

    /// <summary>Tells whether chest stacking is switched on.</summary>
    /// <returns>True when stacking is on.</returns>
    public static bool IsStackingOn()
    {
        bool stackingOn = ChestRegistry.IsStackingOn();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnappingApi.IsStackingOn: returns {stackingOn}");
        }

        return stackingOn;
    }
}
