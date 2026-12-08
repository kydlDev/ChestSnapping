// AdjustmentsFeature.cs - Applies the saved per-prefab point adjustments. Gate: EnableMod and [Offsets] Enable

using ChestSnapping.Configuration;
using ChestSnapping.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace ChestSnapping.Features.Adjustments.Infrastructure;

/// <summary>Applies the saved per-prefab point adjustments. Gate: EnableMod and [Offsets] Enable.</summary>
internal sealed class AdjustmentsFeature : IFeature
{
    internal const string FeatureId = "adjustments";

    /// <summary>True between Start and Stop.</summary>
    internal static bool Running { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsFeature.IsEnabled(): offsets on {ModSettings.OffsetsOn}");
        }

        bool enabled = ModSettings.OffsetsOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsFeature.IsEnabled: returns {enabled}");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("AdjustmentsFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose("AdjustmentsFeature: stopped (running " + Running + ", gate " + IsEnabled() + ")");
        return !Running;
    }
}
