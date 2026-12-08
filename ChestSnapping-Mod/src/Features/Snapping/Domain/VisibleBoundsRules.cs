// VisibleBoundsRules.cs - Pure rule: does a chest's snap box include its visible meshes (not only its ...

using ChestSnapping.Core;

namespace ChestSnapping;

/// <summary>
///     Pure rule: does a chest's snap box include its visible meshes (not only its colliders)? Three settings decide:
///     [Prefabs] Global Visible Bounds (a checkbox), [Prefabs] VisibleBounds (the global value) and the "Visible
///     Bounds" entry of the prefab's own "Offsets - &lt;prefab&gt;" section. No game types, so the unit tests reach all
///     of it.
/// </summary>
internal static class VisibleBoundsRules
{
    /// <summary>The effective value for one prefab.</summary>
    /// <param name="global">
    ///     [Prefabs] Global Visible Bounds: on = every prefab follows <paramref name="globalValue" />.
    /// </param>
    /// <param name="globalValue">[Prefabs] VisibleBounds.</param>
    /// <param name="prefabValue">
    ///     The prefab's own Visible Bounds entry, or null when the prefab has no adjustment section.
    /// </param>
    /// <returns>True when the prefab's snap box includes its visible meshes.</returns>
    internal static bool Effective(bool global, bool globalValue, bool? prefabValue)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("VisibleBoundsRules.Effective", RuleLog.StatusSeconds,
                $"VisibleBoundsRules.Effective(global={global}, globalValue={globalValue}, prefabValue={prefabValue})");
        }

        bool on = global || !prefabValue.HasValue ? globalValue : prefabValue.Value;
        {
            bool returnedAt24 = on;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("VisibleBoundsRules.Effective:24", RuleLog.StatusSeconds,
                    $"VisibleBoundsRules.Effective: returns {returnedAt24} (global switch {global}, global " +
                    $"value {globalValue}, prefab value {prefabValue}) (line 24)");
            }

            return returnedAt24;
        }
    }
}
