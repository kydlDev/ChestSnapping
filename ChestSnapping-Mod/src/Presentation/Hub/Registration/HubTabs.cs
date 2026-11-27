
using BepInEx.Configuration;
using KydlCore.Common;
using ChestSnapping.Core;
using ChestSnapping.Presentation.Hub.Pages;

namespace ChestSnapping.Presentation.Hub.Registration;

/// <summary>What ChestSnapping declares to the KY hub (F6, MIGRATION_PLAN B11): its title, its settings tab (the mod's own sections) and its Adjustments tab (one block per adjusted prefab).</summary>
internal static class HubTabs
{
    internal const string SettingsId = "settings";
    internal const string AdjustmentsId = "adjustments";

    /// <summary>The sections of the settings tab. The per-prefab sections ("Adjust: ...") are drawn by the Adjustments tab, not here.</summary>
    private static readonly string[] SettingsSections = { "General", "Prefabs", "Offsets", "Stacking", "DebugLog" };

    internal static bool RegisterModPage(ConfigFile config)
    {
        global::KydlCore.Features.Hub.Contracts.KyHub.SetModTitle(Plugin.ModGuid, "Chest Snapping");
        var tab = global::KydlCore.Features.Hub.Contracts.KyHub.AddTab(Plugin.ModGuid, SettingsId, "Settings", () => global::KydlCore.Features.Hub.Contracts.KyHub.ConfigEntries(config, SettingsSections), 0);
        var adjust = global::KydlCore.Features.Hub.Contracts.KyHub.AddTab(Plugin.ModGuid, AdjustmentsId, "Adjustments", () => AdjustmentsPage.Build(config), 1);
        ModLog.Verbose("HubTabs: settings tab " + (tab != null ? "registered" : "FAILED") + ", adjustments tab " + (adjust != null ? "registered" : "FAILED"));
        return tab != null && adjust != null;
    }

    internal static bool UnregisterModPage()
    {
        global::KydlCore.Features.Hub.Contracts.KyHub.RemoveTab(Plugin.ModGuid, SettingsId);
        global::KydlCore.Features.Hub.Contracts.KyHub.RemoveTab(Plugin.ModGuid, AdjustmentsId);
        { var returnedAt29 = !global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Plugin.ModGuid, SettingsId) && !global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Plugin.ModGuid, AdjustmentsId); if (RuleLog.IsOn()) ModLog.Verbose($"HubTabs.UnregisterModPage: returns {returnedAt29} (line 29)"); return returnedAt29; }
    }
}
