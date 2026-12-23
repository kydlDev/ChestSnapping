// HubTabs.cs - What ChestSnapping declares to the KY hub (F6, MIGRATION_PLAN B11): its title, its ...

using BepInEx.Configuration;
using ChestSnapping.Bootstrap;
using ChestSnapping.Features.Adjustments.Domain;
using ChestSnapping.Presentation.Hub.Pages;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace ChestSnapping.Presentation.Hub.Registration;

/// <summary>
///     What ChestSnapping declares to the KY hub (F6, MIGRATION_PLAN B11): its title, its settings tab (the mod's own
///     sections) and its Offsets tab (one block per adjusted prefab).
/// </summary>
internal static class HubTabs
{
    /// <summary>
    ///     The hub tab that holds the prefab blocks: the config category "Offsets" (its [Offsets] AdjustedPrefabs list
    ///     entry), with the per-prefab sections drawn as blocks.
    /// </summary>
    internal const string OffsetsGroup = "Offsets";

    /// <summary>
    ///     The sections of the settings tab. The per-prefab sections ("Offsets - ...") are drawn by the Offsets tab,
    ///     not here.
    /// </summary>
    internal static string[] SettingsSections()
    {
        string[] sections = { "General", "Prefabs", OffsetsGroup, "Stacking", "DebugLog" };
        ModLog.Verbose($"HubTabs.SettingsSections: returns {sections.Length} sections");
        return sections;
    }

    /// <summary>The prefab blocks on the Offsets tab. Expected outcome: true when they are there.</summary>
    internal static bool AddAdjustments(ConfigFile config)
    {
        bool added = KyHub.SetGroupPanel(Plugin.ModGuid, OffsetsGroup, () => AdjustmentsPage.Build(config),
            s => AdjustmentKeys.PrefabOf(s) != null);
        ModLog.Verbose($"HubTabs.AddAdjustments: returns {added}");
        return added;
    }

    /// <summary>Removes the prefab blocks. Expected outcome: true when they were there.</summary>
    internal static bool RemoveAdjustments()
    {
        bool removed = KyHub.RemoveGroupPanel(Plugin.ModGuid, OffsetsGroup);
        ModLog.Verbose($"HubTabs.RemoveAdjustments: was there={removed}");
        return removed;
    }
}
