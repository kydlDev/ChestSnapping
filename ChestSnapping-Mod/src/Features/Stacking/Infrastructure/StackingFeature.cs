// StackingFeature.cs - Chests can be placed on other chests without planks or floors. Gate: EnableMod ...

using ChestSnapping.Configuration;
using ChestSnapping.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace ChestSnapping.Features.Stacking.Infrastructure;

/// <summary>
///     Chests can be placed on other chests without planks or floors. Gate: EnableMod and [Stacking] Enable. The work
///     is done by StackingPatch.
/// </summary>
internal sealed class StackingFeature : IFeature
{
    internal const string FeatureId = "stacking";

    /// <summary>True between Start and Stop.</summary>
    internal static bool Running { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackingFeature.IsEnabled(): stacking on {ModSettings.StackingOn}");
        }

        bool enabled = ModSettings.StackingOn;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackingFeature.IsEnabled: returns {enabled}");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("StackingFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose("StackingFeature: stopped (running " + Running + ", gate " + IsEnabled() + ")");
        return !Running;
    }
}
