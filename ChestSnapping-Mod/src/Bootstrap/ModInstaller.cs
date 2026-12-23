// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using BepInEx.Configuration;
using ChestSnapping.Features.Adjustments.Infrastructure;
using ChestSnapping.Features.Snapping.Infrastructure;
using ChestSnapping.Features.Stacking.Infrastructure;
using ChestSnapping.Presentation.Hub.Registration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;

namespace ChestSnapping.Bootstrap;

/// <summary>
///     Starts and stops the mod: its page in the F6 menu and its features (through KydlCore's KyModInstaller).
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, "Chest Snapping", config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        IFeature[] features = new IFeature[]
        {
            new SnappingFeature(),
            new AdjustmentsFeature(),
            new StackingFeature()
        };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }

    /// <inheritdoc />
    protected override bool RegisterPage()
    {
        KyHub.SetModTitle(ModGuid, Title);
        bool settingsAdded = AddSettingsTab(HubTabs.SettingsSections());
        bool tabsAdded = HubTabs.AddAdjustments(Config);
        bool added = settingsAdded && tabsAdded;
        ModLog.Verbose($"ModInstaller.RegisterPage: returns {added}");
        return added;
    }

    /// <inheritdoc />
    protected override bool UnregisterPage()
    {
        bool pageGone = base.UnregisterPage();
        bool tabsGone = HubTabs.RemoveAdjustments();
        bool gone = pageGone && tabsGone;
        ModLog.Verbose($"ModInstaller.UnregisterPage: returns {gone}");
        return gone;
    }
}
