// AdjustmentSections.cs - The config sections behind SnapAdjustments: bind, unbind, read, write, legacy import.

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Adjustments.Domain;
using ChestSnapping.Features.Snapping.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Adjustments.Infrastructure;

/// <summary>
///     The config sections of the adjusted prefabs: which are bound, the cache of what they hold, and every read,
///     write, bind and unbind of them. <see cref="SnapAdjustments" /> is the API on top.
/// </summary>
internal static class AdjustmentSections
{
    private const int Axes = 3; // X, Y, Z
    private const int ZAxis = 2;
    private const int GrowOrder = 4; // manager order of the first Grow entry (Visible 0, Shift 1 to 3)
    private const int PointOrder = 7; // manager order of the first Point entry

    internal static readonly Dictionary<string, AdjustmentEntries> Bound = new(StringComparer.OrdinalIgnoreCase);
    internal static volatile bool Stale = true;
    internal static Dictionary<string, PrefabAdjust> Cache { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    internal static ConfigFile Config { get; set; }

    internal static void Write(AdjustmentEntries e, PrefabAdjust adj)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.Write(adj={adj})");
        }

        bool autoSave = Config.SaveOnConfigSet;
        Config.SaveOnConfigSet = false; // one file write for the whole adjustment, not one per number
        try
        {
            SetVector(e.Shift, 0, adj.Shift);
            SetVector(e.Grow, 0, adj.Grow);
            for (int i = 0; i < SnapLayout.Points.Length; i++)
            {
                Vector3 v;
                SetVector(e.Points, i * Axes, adj.Points.TryGetValue(i, out v) ? v : Vector3.zero);
            }
        }
        finally
        {
            Config.SaveOnConfigSet = autoSave;
            Config.Save();
            Stale = true;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentSections.Write: shift {SnapAdjustText.Csv(adj.Shift)}, " +
                $"grow {SnapAdjustText.Csv(adj.Grow)}, {adj.Points.Count} point offset(s) written");
        }
    }

    private static void SetVector(ConfigEntry<float>[] entries, int at, Vector3 v)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.SetVector(at={at}, v={v})");
        }

        entries[at].Value = Clean(v.x);
        entries[at + 1].Value = Clean(v.y);
        entries[at + ZAxis].Value = Clean(v.z);
    }

    /// <summary>The value as it is written to the file: rounded to 4 decimals (0.1 mm), never -0.</summary>
    private static float Clean(float f)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.Clean(f={f})");
        }

        float r = (float)Math.Round(f, 4);
        float cleaned = r == 0f ? 0f : r;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.Clean: returns {cleaned} for {f}");
        }

        return cleaned;
    }

    internal static void Ensure()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("AdjustmentSections.Ensure", RuleLog.StatusSeconds,
                $"AdjustmentSections.Ensure(): config bound {Config != null}, stale {Stale}");
        }

        if (Config == null || !Stale)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("AdjustmentSections.Ensure:447", RuleLog.StatusSeconds,
                    $"AdjustmentSections.Ensure: returns - config bound {Config != null}, stale {Stale} (line " +
                    $"447)");
            }

            return;
        }

        Sync();
    }

    /// <summary>
    ///     Makes the bound sections match the list: binds the entries of new prefabs, removes those of prefabs that
    ///     left the list, rebuilds the cache.
    /// </summary>
    /// <returns>How many prefabs have a section.</returns>
    internal static int Sync()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentSections.Sync(): {Bound.Count} bound, list '{ModSettings.AdjustedPrefabs.Value}'");
        }

        Stale = false;
        List<string> wanted = AdjustmentKeys.ParseList(ModSettings.AdjustedPrefabs.Value);

        foreach (string name in wanted)
        {
            if (!Bound.ContainsKey(name))
            {
                Bound[name] = BindSection(name);
            }
        }

        var gone = new List<string>();
        foreach (string name in Bound.Keys)
        {
            if (!wanted.Exists(w => string.Equals(w, name, StringComparison.OrdinalIgnoreCase)))
            {
                gone.Add(name);
            }
        }

        foreach (string name in gone)
        {
            UnbindSection(name, Bound[name]);
            Bound.Remove(name);
        }

        var cache = new Dictionary<string, PrefabAdjust>(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, AdjustmentEntries> pair in Bound)
        {
            PrefabAdjust adj = Read(pair.Value);
            if (!adj.IsEmpty)
            {
                cache[pair.Key] = adj;
            }
        }

        Cache = cache;
        int boundCount = Bound.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentSections.Sync: returns {boundCount} prefab(s) with a section ({cache.Count} " +
                $"adjusted, {gone.Count} section(s) removed) (line 242)");
        }

        return boundCount;
    }

    /// <summary>
    ///     The order tag of the n-th entry of a block (0 = first): the manager shows a higher number higher.
    /// </summary>
    private static ConfigurationManagerAttributes OrderOf(int n)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.OrderOf(n={n})");
        }

        var order = new ConfigurationManagerAttributes { Order = 1000 - n };
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.OrderOf: returns order {order.Order} for entry {n}");
        }

        return order;
    }

    private static AdjustmentEntries BindSection(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.BindSection(prefab={prefab})");
        }

        string section = AdjustmentKeys.SectionOf(prefab);
        var e = new AdjustmentEntries();
        const string axes = "metres along the chest's own axes (X right, Y up, Z front)";

        e.Visible = Config.Bind(section, AdjustmentKeys.VisibleBoundsKey,
            ModSettings.VisibleBounds != null && ModSettings.VisibleBounds.Value,
            new ConfigDescription("Measure the snap box of " + prefab +
                                  " from its colliders AND its closed, visible meshes (not the open lid). Used for " +
                                  "this prefab when [Prefabs] Global Visible Bounds is off; " +
                                  "when that is on, every chest follows [Prefabs] VisibleBounds instead.", null,
                OrderOf(0)));

        for (int a = 0; a < Axes; a++)
        {
            e.Shift[a] = Config.Bind(section, AdjustmentKeys.AxisKey("Shift", a), 0f,
                new ConfigDescription(
                    "Moves all 14 snap points of " + prefab + " together along this axis, in " + axes +
                    ". A positive number moves them the way the axis points.", null, OrderOf(1 + a)));
        }

        for (int a = 0; a < Axes; a++)
        {
            e.Grow[a] = Config.Bind(section, AdjustmentKeys.AxisKey("Grow", a), 0f,
                new ConfigDescription(
                    "Added to the half-size of the snap box of " + prefab +
                    " along this axis, in metres: 0.05 makes the box 10 cm bigger on that axis, a negative number " +
                    "makes it smaller.",
                    null, OrderOf(GrowOrder + a)));
        }

        for (int i = 0; i < SnapLayout.Points.Length; i++)
        {
            for (int a = 0; a < Axes; a++)
            {
                e.Points[i * Axes + a] = Config.Bind(section,
                    AdjustmentKeys.PointKey(i, SnapLayout.Points[i].EnglishName, a), 0f,
                    new ConfigDescription(
                        "Moves only snap point " + (i + 1) + " (" + SnapLayout.Points[i].EnglishName + ") of " +
                        prefab + ", in " + axes + ". Point numbers follow the Q / E cycling order.", null,
                        OrderOf(PointOrder + i * Axes + a)));
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentSections.BindSection: returns the entries of section '{section}' " +
                $"({e.Shift.Length + e.Grow.Length + e.Points.Length} entries) (line 278)");
        }

        return e;
    }

    private static void UnbindSection(string prefab, AdjustmentEntries e)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.UnbindSection(prefab={prefab})");
        }

        var all = new List<ConfigEntry<float>>(e.Shift);
        all.AddRange(e.Grow);
        all.AddRange(e.Points);
        var map = (IDictionary<ConfigDefinition, ConfigEntryBase>)Config;
        int removed = 0;
        foreach (ConfigEntry<float> entry in all)
        {
            if (map.Remove(entry.Definition))
            {
                removed++;
            }
        }

        if (e.Visible != null && map.Remove(e.Visible.Definition))
        {
            removed++;
        }

        Config.Save();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentSections.UnbindSection: removed {removed} of {all.Count + 1} entries of '{prefab}'");
        }
    }

    private static PrefabAdjust Read(AdjustmentEntries e)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.Read(e={e})");
        }

        var adj = new PrefabAdjust
        {
            Shift = new Vector3(e.Shift[0].Value, e.Shift[1].Value, e.Shift[2].Value),
            Grow = new Vector3(e.Grow[0].Value, e.Grow[1].Value, e.Grow[2].Value)
        };

        for (int i = 0; i < SnapLayout.Points.Length; i++)
        {
            var v = new Vector3(e.Points[i * 3].Value, e.Points[i * 3 + 1].Value, e.Points[i * 3 + 2].Value);
            if (v != Vector3.zero)
            {
                adj.Points[i] = v;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentSections.Read: returns shift {SnapAdjustText.Csv(adj.Shift)}, " +
                $"grow {SnapAdjustText.Csv(adj.Grow)}, {adj.Points.Count} point offset(s) (line 310)");
        }

        return adj;
    }

    // ---------------------------------------------------------------- the old one-line text (read once, then moved
    // into the sections)

    /// <summary>
    ///     Text format of the old [Offsets] PrefabAdjustments entry (entries separated by ';', one entry per prefab):
    ///     MyMod_Crate: shift=0,0.05,0 grow=-0.02,0,-0.02 p5=0,0.1,0; OtherChest: grow=0.1,0,0 Numbers use '.' as
    ///     decimal separator. The entry is emptied after its values were moved.
    /// </summary>
    /// <returns>How many prefabs were moved.</returns>
    internal static int ImportLegacy(string text)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentSections.ImportLegacy(text={text})");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            const int NothingToImport = 0;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"AdjustmentSections.ImportLegacy: returns {NothingToImport} - the old text entry is empty " +
                    $"(text='{text}')");
            }

            return NothingToImport;
        }

        Dictionary<string, PrefabAdjust> map = SnapAdjustText.ParseLegacy(text);
        foreach (KeyValuePair<string, PrefabAdjust> pair in map)
        {
            ModSettings.AdjustedPrefabs.Value = AdjustmentKeys.AddName(ModSettings.AdjustedPrefabs.Value, pair.Key);
        }

        Sync();
        foreach (KeyValuePair<string, PrefabAdjust> pair in map)
        {
            AdjustmentEntries e;
            if (Bound.TryGetValue(pair.Key, out e))
            {
                Write(e, pair.Value);
            }
        }

        ModSettings.Adjustments.Value = string.Empty;
        Config.Save();
        int imported = map.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentSections.ImportLegacy: returns {imported} prefab(s) moved into their own sections " +
                $"(line 348)");
        }

        return imported;
    }
}

/// <summary>The bound config entries of one adjusted prefab.</summary>
internal sealed class AdjustmentEntries
{
    internal readonly ConfigEntry<float>[] Grow = new ConfigEntry<float>[3];
    internal readonly ConfigEntry<float>[] Points = new ConfigEntry<float>[14 * 3];
    internal readonly ConfigEntry<float>[] Shift = new ConfigEntry<float>[3];
    internal ConfigEntry<bool> Visible;
}
