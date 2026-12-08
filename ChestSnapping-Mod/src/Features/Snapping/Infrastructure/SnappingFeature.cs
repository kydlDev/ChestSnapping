// SnappingFeature.cs - Snap points on chests. Gate: EnableMod and [Prefabs] Enable. The pieces are ...

using ChestSnapping.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace ChestSnapping;

/// <summary>
///     Snap points on chests. Gate: EnableMod and [Prefabs] Enable. The pieces are updated by Plugin.Update after a
///     switch changes.
/// </summary>
internal sealed class SnappingFeature : IFeature
{
    internal const string FeatureId = "snapping";

    /// <summary>True between Start and Stop.</summary>
    internal static bool Running { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnappingFeature.IsEnabled(): prefabs on {ModSettings.PrefabsOn}");
        }

        {
            bool returnedAt23 = ModSettings.PrefabsOn;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SnappingFeature.IsEnabled: returns {returnedAt23} (line 23)");
            }

            return returnedAt23;
        }
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("SnappingFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose("SnappingFeature: stopped (running " + Running + ", gate " + IsEnabled() + ")");
        return !Running;
    }
}
