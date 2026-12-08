// HubTabs.cs - What ChestSnapping declares to the KY hub (F6, MIGRATION_PLAN B11): its title, its ...

using BepInEx.Configuration;
using ChestSnapping.Core;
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
    internal const string SettingsId = "settings";

    /// <summary>
    ///     The hub tab that holds the prefab blocks: the config category "Offsets" (its [Offsets] AdjustedPrefabs list
    ///     entry), with the per-prefab sections drawn as blocks.
    /// </summary>
    internal const string OffsetsGroup = "Offsets";

    /// <summary>
    ///     The sections of the settings tab. The per-prefab sections ("Offsets - ...") are drawn by the Offsets tab,
    ///     not here.
    /// </summary>
    private static readonly string[] SettingsSections = { "General", "Prefabs", "Offsets", "Stacking", "DebugLog" };

    internal static bool RegisterModPage(ConfigFile config)
    {
        KyHub.SetModTitle(Plugin.ModGuid, "Chest Snapping");
        KyTab tab = KyHub.AddTab(Plugin.ModGuid, SettingsId, "Settings",
            () => KyHub.ConfigEntries(config, SettingsSections));
        bool adjust = KyHub.SetGroupPanel(Plugin.ModGuid, OffsetsGroup, () => AdjustmentsPage.Build(config),
            s => AdjustmentKeys.PrefabOf(s) != null);
        ModLog.Verbose("HubTabs: settings tab " + (tab != null ? "registered" : "FAILED") +
                       ", prefab blocks panel on the Offsets tab " + (adjust ? "registered" : "FAILED"));
        {
            bool returnedAt38 = tab != null && adjust;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"HubTabs.RegisterModPage: returns {returnedAt38} (line 38)");
            }

            return returnedAt38;
        }
    }

    internal static bool UnregisterModPage()
    {
        KyHub.RemoveTab(Plugin.ModGuid, SettingsId);
        KyHub.RemoveGroupPanel(Plugin.ModGuid, OffsetsGroup);
        {
            bool returnedAt29 = !KyHub.HasTab(Plugin.ModGuid, SettingsId);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"HubTabs.UnregisterModPage: returns {returnedAt29} (line 49)");
            }

            return returnedAt29;
        }
    }
}
