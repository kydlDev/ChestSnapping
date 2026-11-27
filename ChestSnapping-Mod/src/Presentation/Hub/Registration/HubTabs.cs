
using BepInEx.Configuration;
using KydlCore.Common;
using ChestSnapping.Core;
using ChestSnapping.Presentation.Hub.Pages;

namespace ChestSnapping.Presentation.Hub.Registration;

/// <summary>What ChestSnapping declares to the KY hub (F6, MIGRATION_PLAN B11): its title, its settings tab (the mod's own sections) and its Offsets tab (one block per adjusted prefab).</summary>
internal static class HubTabs
{
    internal const string SettingsId = "settings";
    /// <summary>The hub tab that holds the prefab blocks: the config category "Offsets" (its [Offsets] AdjustedPrefabs list entry), with the per-prefab sections drawn as blocks.</summary>
    internal const string OffsetsGroup = "Offsets";

    /// <summary>The sections of the settings tab. The per-prefab sections ("Offsets - ...") are drawn by the Offsets tab, not here.</summary>
    private static readonly string[] SettingsSections = { "General", "Prefabs", "Offsets", "Stacking", "DebugLog" };

    internal static bool RegisterModPage(ConfigFile config)
    {
        global::KydlCore.Features.Hub.Contracts.KyHub.SetModTitle(Plugin.ModGuid, "Chest Snapping");
        var tab = global::KydlCore.Features.Hub.Contracts.KyHub.AddTab(Plugin.ModGuid, SettingsId, "Settings", () => global::KydlCore.Features.Hub.Contracts.KyHub.ConfigEntries(config, SettingsSections), 0);
        bool adjust = global::KydlCore.Features.Hub.Contracts.KyHub.SetGroupPanel(Plugin.ModGuid, OffsetsGroup, () => AdjustmentsPage.Build(config), s => AdjustmentKeys.PrefabOf(s) != null);
        ModLog.Verbose("HubTabs: settings tab " + (tab != null ? "registered" : "FAILED") + ", prefab blocks panel on the Offsets tab " + (adjust ? "registered" : "FAILED"));
        return tab != null && adjust;
    }

    internal static bool UnregisterModPage()
    {
        global::KydlCore.Features.Hub.Contracts.KyHub.RemoveTab(Plugin.ModGuid, SettingsId);
        global::KydlCore.Features.Hub.Contracts.KyHub.RemoveGroupPanel(Plugin.ModGuid, OffsetsGroup);
        { var returnedAt29 = !global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Plugin.ModGuid, SettingsId); if (RuleLog.IsOn()) ModLog.Verbose($"HubTabs.UnregisterModPage: returns {returnedAt29} (line 29)"); return returnedAt29; }
    }
}
