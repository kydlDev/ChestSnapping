// SnapAdjustments.cs - Per-prefab tweaks applied on top of the automatically computed snap point ...

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Adjustments.Domain;
using ChestSnapping.Features.Snapping.Domain;
using ChestSnapping.Features.Snapping.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Adjustments.Infrastructure;

/// <summary>
///     Per-prefab tweaks applied on top of the automatically computed snap point positions. All values are in meters,
///     in the chest's own local axes (+X right, +Y up, +Z front).
/// </summary>
internal sealed class PrefabAdjust
{
    /// <summary>Extra offset for single points, keyed by index into <see cref="SnapLayout.Points" />.</summary>
    internal readonly Dictionary<int, Vector3> Points = new();

    /// <summary>
    ///     Added to the box's half-size on each axis. +0.05 makes the box 10 cm bigger along that axis, negative values
    ///     shrink it (handy for chests with an oversized invisible collider).
    /// </summary>
    internal Vector3 Grow;

    /// <summary>Moves the whole snap box, i.e. all 14 points together.</summary>
    internal Vector3 Shift;

    internal bool IsEmpty => Shift == Vector3.zero && Grow == Vector3.zero && Points.Count == 0;
}

/// <summary>
///     The saved per-prefab adjustments. Storage (2.2): every adjusted prefab has its own config section "Offsets -
///     &lt;
///     prefab&gt;" with a number entry per value (Shift X / Y / Z, Grow X / Y / Z, Point N ... X / Y / Z), so the F6
///     hub, the F1 manager, Gale and a text editor all show and change the same numbers. [Offsets] AdjustedPrefabs
///     lists which prefabs have a section; an entry is bound (and shows up) only for those. The old single-line
///     [Offsets] PrefabAdjustments text is read once and moved into the sections (ImportLegacy). All reads and writes
///     are on the main thread; a config change made elsewhere only marks the cache stale (the next read rebuilds it).
/// </summary>
internal static class SnapAdjustments
{
    /// <summary>
    ///     Called once from ModSettings.Bind, after [Offsets] AdjustedPrefabs and the legacy text entry are bound.
    /// </summary>
    /// <param name="config">The plugin's config file.</param>
    /// <returns>How many prefabs have a section now.</returns>
    internal static int Initialize(ConfigFile config)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.Initialize(config={config})");
        }

        AdjustmentSections.Config = config;
        AdjustmentSections.Config.SettingChanged += (s, e) => AdjustmentSections.Stale = true;
        int imported = AdjustmentSections.ImportLegacy(ModSettings.Adjustments.Value);
        int count = AdjustmentSections.Sync();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"SnapAdjustments.Initialize: returns {count} prefab(s) with a section, {imported} moved " +
                $"from the old text entry (line 79)");
        }

        return count;
    }

    /// <summary>The prefabs that have an adjustment section, in the order they were added.</summary>
    internal static List<string> Names()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.Names", RuleLog.StatusSeconds,
                $"SnapAdjustments.Names(): stale {AdjustmentSections.Stale}, {AdjustmentSections.Bound.Count} bound");
        }

        AdjustmentSections.Ensure();
        List<string> names = AdjustmentKeys.ParseList(ModSettings.AdjustedPrefabs.Value);
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.Names:88", RuleLog.StatusSeconds,
                $"SnapAdjustments.Names: returns {names.Count} prefab(s)");
        }

        return names;
    }

    /// <summary>How many config entries the prefab's section has right now (0 when it is not in the list).</summary>
    internal static int EntryCount(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.EntryCount(prefab={prefab})");
        }

        AdjustmentSections.Ensure();
        AdjustmentEntries e;
        int count = prefab != null && AdjustmentSections.Bound.TryGetValue(prefab.Trim(), out e)
            ? e.Shift.Length + e.Grow.Length + e.Points.Length + 1
            : 0;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"SnapAdjustments.EntryCount: returns {count} entries for '{prefab}'");
        }

        return count;
    }

    /// <summary>
    ///     The adjustment that is applied to chests: the saved one, or null when [Offsets] Enable (or EnableMod) is
    ///     off.
    /// </summary>
    internal static PrefabAdjust Active(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.Active", RuleLog.StatusSeconds, $"SnapAdjustments.Active(prefab={prefab})");
        }

        PrefabAdjust active = ModSettings.OffsetsOn ? Get(prefab) : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.Active:96", RuleLog.StatusSeconds,
                $"SnapAdjustments.Active: returns {active}");
        }

        return active;
    }

    /// <summary>The prefab's own Visible Bounds entry, or null when the prefab has no adjustment section.</summary>
    internal static bool? VisibleBoundsOf(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.VisibleBoundsOf", RuleLog.StatusSeconds,
                $"SnapAdjustments.VisibleBoundsOf(prefab={prefab})");
        }

        AdjustmentSections.Ensure();
        AdjustmentEntries e;
        bool? own = prefab != null && AdjustmentSections.Bound.TryGetValue(prefab.Trim(), out e)
            ? e.Visible.Value
            : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.VisibleBoundsOf:110", RuleLog.StatusSeconds,
                $"SnapAdjustments.VisibleBoundsOf: returns {own} for '{prefab}'");
        }

        return own;
    }

    /// <summary>
    ///     Sets the prefab's own Visible Bounds entry (adding the prefab to the adjusted list when needed).
    /// </summary>
    /// <returns>True when the prefab has the entry afterwards.</returns>
    internal static bool SetVisibleBounds(string prefab, bool on)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.SetVisibleBounds(prefab={prefab}, on={on})");
        }

        bool listed = Add(prefab);
        if (!listed)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"SnapAdjustments.SetVisibleBounds: returns {listed} - '{prefab}' is not a usable prefab name");
            }

            return listed;
        }

        AdjustmentSections.Bound[prefab.Trim()].Visible.Value = on;
        AdjustmentSections.Stale = true;
        bool applied = AdjustmentSections.Bound[prefab.Trim()].Visible.Value == on;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"SnapAdjustments.SetVisibleBounds: returns {applied} for '{prefab}' set to {on}");
        }

        return applied;
    }

    /// <summary>
    ///     Does this prefab's snap box include its visible meshes (Global Visible Bounds, VisibleBounds and the
    ///     prefab's own entry)?
    /// </summary>
    internal static bool VisibleBoundsOn(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.VisibleBoundsOn", RuleLog.StatusSeconds,
                $"SnapAdjustments.VisibleBoundsOn(prefab={prefab})");
        }

        bool global = ModSettings.GlobalVisibleBounds == null || ModSettings.GlobalVisibleBounds.Value;
        bool globalValue = ModSettings.VisibleBounds != null && ModSettings.VisibleBounds.Value;
        bool visible = VisibleBoundsRules.Effective(global, globalValue, VisibleBoundsOf(prefab));
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.VisibleBoundsOn:124", RuleLog.StatusSeconds,
                $"SnapAdjustments.VisibleBoundsOn: returns {visible} for '{prefab}'");
        }

        return visible;
    }

    /// <summary>
    ///     The saved adjustment for this prefab, or null if it has none (a listed prefab whose values are all zero has
    ///     none either).
    /// </summary>
    internal static PrefabAdjust Get(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.Get", RuleLog.StatusSeconds, $"SnapAdjustments.Get(prefab={prefab})");
        }

        AdjustmentSections.Ensure();
        PrefabAdjust adj;
        PrefabAdjust cached = prefab != null && AdjustmentSections.Cache.TryGetValue(prefab, out adj) ? adj : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.Get:250", RuleLog.StatusSeconds,
                $"SnapAdjustments.Get: returns {cached}");
        }

        return cached;
    }

    // ---------------------------------------------------------------- editing (the hub page, the console commands)

    /// <summary>Adds a prefab to the adjusted list (its section appears with all values at 0).</summary>
    /// <returns>True when the prefab is in the list afterwards; false for a name that cannot be used.</returns>
    internal static bool Add(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.Add(prefab={prefab})");
        }

        bool usable = AdjustmentKeys.IsValidName(prefab);
        if (!usable)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SnapAdjustments.Add: returns {usable} - '{prefab}' is not a usable prefab name");
            }

            return usable;
        }

        ModSettings.AdjustedPrefabs.Value = AdjustmentKeys.AddName(ModSettings.AdjustedPrefabs.Value, prefab);
        AdjustmentSections.Sync();
        bool added = AdjustmentSections.Bound.ContainsKey(prefab.Trim());
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.Add: returns {added} for '{prefab.Trim()}'");
        }

        return added;
    }

    /// <summary>Takes a prefab out of the list and removes its section (the values are lost).</summary>
    /// <returns>True when it was in the list.</returns>
    internal static bool Remove(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.Remove(prefab={prefab})");
        }

        bool was = prefab != null && AdjustmentSections.Bound.ContainsKey(prefab.Trim());
        ModSettings.AdjustedPrefabs.Value = AdjustmentKeys.RemoveName(ModSettings.AdjustedPrefabs.Value, prefab);
        AdjustmentSections.Sync();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.Remove: returns {was} for '{prefab}'");
        }

        return was;
    }

    /// <summary>
    ///     Applies <paramref name="change" /> to the prefab's adjustment (adding the prefab to the list when needed)
    ///     and writes the values to the config.
    /// </summary>
    internal static void Edit(string prefab, Action<PrefabAdjust> change)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustments.Edit(prefab={prefab}, change={change})");
        }

        if (!Add(prefab))
        {
            ModLog.Warn("SnapAdjustments.Edit: '" + prefab + "' cannot be adjusted (not a usable prefab name).");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"SnapAdjustments.Edit: returns - inputs (prefab={prefab}, change={change})");
            }

            return;
        }

        PrefabAdjust adj = Get(prefab) ?? new PrefabAdjust();
        change(adj);
        AdjustmentSections.Write(AdjustmentSections.Bound[prefab.Trim()], adj);
    }

    // ---------------------------------------------------------------- the config sections

    /// <summary>
    ///     Re-reads the list (called after every config change that can have touched it) and rebuilds what is stale.
    /// </summary>
    internal static void Refresh()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustments.Refresh", RuleLog.StatusSeconds,
                $"SnapAdjustments.Refresh(): stale {AdjustmentSections.Stale}");
        }

        AdjustmentSections.Ensure();
    }
}
