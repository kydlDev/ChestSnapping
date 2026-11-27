
using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using KydlCore.Common;
using UnityEngine;
using ChestSnapping.Core;

namespace ChestSnapping;

/// <summary>
/// Per-prefab tweaks applied on top of the automatically computed snap point positions.
/// All values are in meters, in the chest's own local axes (+X right, +Y up, +Z front).
/// </summary>
internal sealed class PrefabAdjust
{
    /// <summary>Moves the whole snap box, i.e. all 14 points together.</summary>
    public Vector3 Shift;

    /// <summary>
    /// Added to the box's half-size on each axis. +0.05 makes the box 10 cm bigger along that axis,
    /// negative values shrink it (handy for chests with an oversized invisible collider).
    /// </summary>
    public Vector3 Grow;

    /// <summary>Extra offset for single points, keyed by index into <see cref="SnapLayout.Points"/>.</summary>
    public readonly Dictionary<int, Vector3> Points = new Dictionary<int, Vector3>();

    public bool IsEmpty
    {
        get { return Shift == Vector3.zero && Grow == Vector3.zero && Points.Count == 0; }
    }
}

/// <summary>
/// The saved per-prefab adjustments. Storage (2.2): every adjusted prefab has its own config section "Offsets - &lt;prefab&gt;" with a number entry per value
/// (Shift X / Y / Z, Grow X / Y / Z, Point N ... X / Y / Z), so the F6 hub, the F1 manager, Gale and a text editor all show and change the same numbers.
/// [Offsets] AdjustedPrefabs lists which prefabs have a section; an entry is bound (and shows up) only for those. The old single-line
/// [Offsets] PrefabAdjustments text is read once and moved into the sections (ImportLegacy).
/// All reads and writes are on the main thread; a config change made elsewhere only marks the cache stale (the next read rebuilds it).
/// </summary>
internal static class SnapAdjustments
{
    private sealed class Entries
    {
        public readonly ConfigEntry<float>[] Shift = new ConfigEntry<float>[3];
        public readonly ConfigEntry<float>[] Grow = new ConfigEntry<float>[3];
        public readonly ConfigEntry<float>[] Points = new ConfigEntry<float>[14 * 3];
        public ConfigEntry<bool> Visible;
    }

    private static readonly Dictionary<string, Entries> Bound = new Dictionary<string, Entries>(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, PrefabAdjust> _cache = new Dictionary<string, PrefabAdjust>(StringComparer.OrdinalIgnoreCase);
    private static ConfigFile _config;
    private static volatile bool _stale = true;

    /// <summary>Called once from ModSettings.Bind, after [Offsets] AdjustedPrefabs and the legacy text entry are bound.</summary>
    /// <param name="config">The plugin's config file.</param>
    /// <returns>How many prefabs have a section now.</returns>
    internal static int Initialize(ConfigFile config)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Initialize(config={config})");
        _config = config;
        _config.SettingChanged += (s, e) => _stale = true;
        int imported = ImportLegacy(ModSettings.Adjustments.Value);
        int count = Sync();
        { var returnedAt79 = count; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Initialize: returns {returnedAt79} prefab(s) with a section, {imported} moved from the old text entry (line 79)"); return returnedAt79; }
    }

    /// <summary>The prefabs that have an adjustment section, in the order they were added.</summary>
    internal static List<string> Names()
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Names", 2d, $"SnapAdjustments.Names(): stale {_stale}, {Bound.Count} bound");
        Ensure();
        { var returnedAt88 = AdjustmentKeys.ParseList(ModSettings.AdjustedPrefabs.Value); if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Names:88", 2d, $"SnapAdjustments.Names: returns {returnedAt88.Count} prefab(s) (line 88)"); return returnedAt88; }
    }

    /// <summary>How many config entries the prefab's section has right now (0 when it is not in the list).</summary>
    internal static int EntryCount(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.EntryCount(prefab={prefab})");
        Ensure();
        Entries e;
        int count = prefab != null && Bound.TryGetValue(prefab.Trim(), out e) ? e.Shift.Length + e.Grow.Length + e.Points.Length + 1 : 0;
        { var returnedAt104 = count; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.EntryCount: returns {returnedAt104} entries for '{prefab}' (line 104)"); return returnedAt104; }
    }

    /// <summary>The adjustment that is applied to chests: the saved one, or null when [Offsets] Enable (or EnableMod) is off.</summary>
    internal static PrefabAdjust Active(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Active", 2d, $"SnapAdjustments.Active(prefab={prefab})");
        { var returnedAt96 = ModSettings.OffsetsOn ? Get(prefab) : null; if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Active:96", 2d, $"SnapAdjustments.Active: returns {returnedAt96} (line 96)"); return returnedAt96; }
    }

    /// <summary>The prefab's own Visible Bounds entry, or null when the prefab has no adjustment section.</summary>
    internal static bool? VisibleBoundsOf(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.VisibleBoundsOf", 2d, $"SnapAdjustments.VisibleBoundsOf(prefab={prefab})");
        Ensure();
        Entries e;
        bool? own = prefab != null && Bound.TryGetValue(prefab.Trim(), out e) ? e.Visible.Value : (bool?)null;
        { var returnedAt110 = own; if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.VisibleBoundsOf:110", 2d, $"SnapAdjustments.VisibleBoundsOf: returns {returnedAt110} for '{prefab}' (line 110)"); return returnedAt110; }
    }

    /// <summary>Sets the prefab's own Visible Bounds entry (adding the prefab to the adjusted list when needed).</summary>
    /// <returns>True when the prefab has the entry afterwards.</returns>
    internal static bool SetVisibleBounds(string prefab, bool on)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.SetVisibleBounds(prefab={prefab}, on={on})");
        if (!Add(prefab))
        {
            { var returnedAt117 = false; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.SetVisibleBounds: returns {returnedAt117} - '{prefab}' is not a usable prefab name (line 117)"); return returnedAt117; }
        }

        Bound[prefab.Trim()].Visible.Value = on;
        _stale = true;
        { var returnedAt125 = Bound[prefab.Trim()].Visible.Value == on; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.SetVisibleBounds: returns {returnedAt125} for '{prefab}' set to {on} (line 125)"); return returnedAt125; }
    }

    /// <summary>Does this prefab's snap box include its visible meshes (Global Visible Bounds, VisibleBounds and the prefab's own entry)?</summary>
    internal static bool VisibleBoundsOn(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.VisibleBoundsOn", 2d, $"SnapAdjustments.VisibleBoundsOn(prefab={prefab})");
        bool global = ModSettings.GlobalVisibleBounds == null || ModSettings.GlobalVisibleBounds.Value;
        bool globalValue = ModSettings.VisibleBounds != null && ModSettings.VisibleBounds.Value;
        { var returnedAt124 = VisibleBoundsRules.Effective(global, globalValue, VisibleBoundsOf(prefab)); if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.VisibleBoundsOn:124", 2d, $"SnapAdjustments.VisibleBoundsOn: returns {returnedAt124} for '{prefab}' (line 124)"); return returnedAt124; }
    }

    /// <summary>The saved adjustment for this prefab, or null if it has none (a listed prefab whose values are all zero has none either).</summary>
    internal static PrefabAdjust Get(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Get", 2d, $"SnapAdjustments.Get(prefab={prefab})");
        Ensure();
        PrefabAdjust adj;
        { var returnedAt105 = prefab != null && _cache.TryGetValue(prefab, out adj) ? adj : null; if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Get:105", 2d, $"SnapAdjustments.Get: returns {returnedAt105} (line 105)"); return returnedAt105; }
    }

    // ---------------------------------------------------------------- editing (the hub page, the console commands)

    /// <summary>Adds a prefab to the adjusted list (its section appears with all values at 0).</summary>
    /// <returns>True when the prefab is in the list afterwards; false for a name that cannot be used.</returns>
    internal static bool Add(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Add(prefab={prefab})");
        if (!AdjustmentKeys.IsValidName(prefab))
        {
            { var returnedAt117 = false; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Add: returns {returnedAt117} - '{prefab}' is not a usable prefab name (line 117)"); return returnedAt117; }
        }

        ModSettings.AdjustedPrefabs.Value = AdjustmentKeys.AddName(ModSettings.AdjustedPrefabs.Value, prefab);
        Sync();
        { var returnedAt123 = Bound.ContainsKey(prefab.Trim()); if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Add: returns {returnedAt123} for '{prefab.Trim()}' (line 123)"); return returnedAt123; }
    }

    /// <summary>Takes a prefab out of the list and removes its section (the values are lost).</summary>
    /// <returns>True when it was in the list.</returns>
    internal static bool Remove(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Remove(prefab={prefab})");
        bool was = prefab != null && Bound.ContainsKey(prefab.Trim());
        ModSettings.AdjustedPrefabs.Value = AdjustmentKeys.RemoveName(ModSettings.AdjustedPrefabs.Value, prefab);
        Sync();
        { var returnedAt134 = was; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Remove: returns {returnedAt134} for '{prefab}' (line 134)"); return returnedAt134; }
    }

    /// <summary>Applies <paramref name="change"/> to the prefab's adjustment (adding the prefab to the list when needed) and writes the values to the config.</summary>
    internal static void Edit(string prefab, Action<PrefabAdjust> change)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Edit(prefab={prefab}, change={change})");
        if (!Add(prefab))
        {
            ModLog.Warn("SnapAdjustments.Edit: '" + prefab + "' cannot be adjusted (not a usable prefab name).");
            { if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Edit: returns (line 146) - '{prefab}' is not a usable prefab name"); return; }
        }

        PrefabAdjust adj = Get(prefab) ?? new PrefabAdjust();
        change(adj);
        Write(Bound[prefab.Trim()], adj);
    }

    private static void Write(Entries e, PrefabAdjust adj)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Write(adj={adj})");
        bool autoSave = _config.SaveOnConfigSet;
        _config.SaveOnConfigSet = false; // one file write for the whole adjustment, not one per number
        try
        {
            SetVector(e.Shift, 0, adj.Shift);
            SetVector(e.Grow, 0, adj.Grow);
            for (int i = 0; i < SnapLayout.Points.Length; i++)
            {
                Vector3 v;
                SetVector(e.Points, i * 3, adj.Points.TryGetValue(i, out v) ? v : Vector3.zero);
            }
        }
        finally
        {
            _config.SaveOnConfigSet = autoSave;
            _config.Save();
            _stale = true;
        }

        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Write: shift {Csv(adj.Shift)}, grow {Csv(adj.Grow)}, {adj.Points.Count} point offset(s) written");
    }

    private static void SetVector(ConfigEntry<float>[] entries, int at, Vector3 v)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.SetVector(at={at}, v={v})");
        entries[at].Value = Clean(v.x);
        entries[at + 1].Value = Clean(v.y);
        entries[at + 2].Value = Clean(v.z);
    }

    /// <summary>The value as it is written to the file: rounded to 4 decimals (0.1 mm), never -0.</summary>
    private static float Clean(float f)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Clean(f={f})");
        float r = (float)Math.Round(f, 4);
        { var returnedAt187 = r == 0f ? 0f : r; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Clean: returns {returnedAt187} for {f} (line 187)"); return returnedAt187; }
    }

    // ---------------------------------------------------------------- the config sections

    /// <summary>Re-reads the list (called after every config change that can have touched it) and rebuilds what is stale.</summary>
    internal static void Refresh()
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Refresh", 2d, $"SnapAdjustments.Refresh(): stale {_stale}");
        Ensure();
    }

    private static void Ensure()
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Ensure", 2d, $"SnapAdjustments.Ensure(): config bound {_config != null}, stale {_stale}");
        if (_config == null || !_stale)
        {
            { if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.Ensure:203", 2d, $"SnapAdjustments.Ensure: returns - config bound {_config != null}, stale {_stale} (line 203)"); return; }
        }

        Sync();
    }

    /// <summary>Makes the bound sections match the list: binds the entries of new prefabs, removes those of prefabs that left the list, rebuilds the cache.</summary>
    /// <returns>How many prefabs have a section.</returns>
    private static int Sync()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Sync(): {Bound.Count} bound, list '{ModSettings.AdjustedPrefabs.Value}'");
        _stale = false;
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
        foreach (KeyValuePair<string, Entries> pair in Bound)
        {
            PrefabAdjust adj = Read(pair.Value);
            if (!adj.IsEmpty)
            {
                cache[pair.Key] = adj;
            }
        }

        _cache = cache;
        { var returnedAt242 = Bound.Count; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Sync: returns {returnedAt242} prefab(s) with a section ({cache.Count} adjusted, {gone.Count} section(s) removed) (line 242)"); return returnedAt242; }
    }

    /// <summary>The order tag of the n-th entry of a block (0 = first): the manager shows a higher number higher.</summary>
    private static ConfigurationManagerAttributes OrderOf(int n)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.OrderOf(n={n})");
        { var returnedAt1 = new ConfigurationManagerAttributes { Order = 1000 - n }; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.OrderOf: returns order {returnedAt1.Order} for entry {n} (line 1)"); return returnedAt1; }
    }

    private static Entries BindSection(string prefab)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.BindSection(prefab={prefab})");
        string section = AdjustmentKeys.SectionOf(prefab);
        var e = new Entries();
        const string axes = "metres along the chest's own axes (X right, Y up, Z front)";

        e.Visible = _config.Bind(section, AdjustmentKeys.VisibleBoundsKey, ModSettings.VisibleBounds != null && ModSettings.VisibleBounds.Value,
            new ConfigDescription("Measure the snap box of " + prefab + " from its colliders AND its closed, visible meshes (not the open lid). Used for this prefab when [Prefabs] Global Visible Bounds is off; " +
                "when that is on, every chest follows [Prefabs] VisibleBounds instead.", null, OrderOf(0)));

        for (int a = 0; a < 3; a++)
        {
            e.Shift[a] = _config.Bind(section, AdjustmentKeys.AxisKey("Shift", a), 0f,
                new ConfigDescription("Moves all 14 snap points of " + prefab + " together along this axis, in " + axes + ". A positive number moves them the way the axis points.", null, OrderOf(1 + a)));
        }

        for (int a = 0; a < 3; a++)
        {
            e.Grow[a] = _config.Bind(section, AdjustmentKeys.AxisKey("Grow", a), 0f,
                new ConfigDescription("Added to the half-size of the snap box of " + prefab + " along this axis, in metres: 0.05 makes the box 10 cm bigger on that axis, a negative number makes it smaller.", null, OrderOf(4 + a)));
        }

        for (int i = 0; i < SnapLayout.Points.Length; i++)
        {
            for (int a = 0; a < 3; a++)
            {
                e.Points[i * 3 + a] = _config.Bind(section, AdjustmentKeys.PointKey(i, SnapLayout.Points[i].EnglishName, a), 0f,
                    new ConfigDescription("Moves only snap point " + (i + 1) + " (" + SnapLayout.Points[i].EnglishName + ") of " + prefab + ", in " + axes + ". Point numbers follow the Q / E cycling order.", null, OrderOf(7 + i * 3 + a)));
            }
        }

        { var returnedAt278 = e; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.BindSection: returns the entries of section '{section}' ({e.Shift.Length + e.Grow.Length + e.Points.Length} entries) (line 278)"); return returnedAt278; }
    }

    private static void UnbindSection(string prefab, Entries e)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.UnbindSection(prefab={prefab})");
        var all = new List<ConfigEntry<float>>(e.Shift);
        all.AddRange(e.Grow);
        all.AddRange(e.Points);
        var map = (IDictionary<ConfigDefinition, ConfigEntryBase>)_config;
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

        _config.Save();
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.UnbindSection: removed {removed} of {all.Count + 1} entries of '{prefab}'");
    }

    private static PrefabAdjust Read(Entries e)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Read(e={e})");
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

        { var returnedAt310 = adj; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Read: returns shift {Csv(adj.Shift)}, grow {Csv(adj.Grow)}, {adj.Points.Count} point offset(s) (line 310)"); return returnedAt310; }
    }

    // ---------------------------------------------------------------- the old one-line text (read once, then moved into the sections)

    /// <summary>
    /// Text format of the old [Offsets] PrefabAdjustments entry (entries separated by ';', one entry per prefab):
    ///   MyMod_Crate: shift=0,0.05,0 grow=-0.02,0,-0.02 p5=0,0.1,0; OtherChest: grow=0.1,0,0
    /// Numbers use '.' as decimal separator. The entry is emptied after its values were moved.
    /// </summary>
    /// <returns>How many prefabs were moved.</returns>
    private static int ImportLegacy(string text)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.ImportLegacy(text={text})");
        if (string.IsNullOrWhiteSpace(text))
        {
            { var returnedAt327 = 0; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.ImportLegacy: returns {returnedAt327} - the old text entry is empty (line 327)"); return returnedAt327; }
        }

        Dictionary<string, PrefabAdjust> map = ParseLegacy(text);
        foreach (KeyValuePair<string, PrefabAdjust> pair in map)
        {
            ModSettings.AdjustedPrefabs.Value = AdjustmentKeys.AddName(ModSettings.AdjustedPrefabs.Value, pair.Key);
        }

        Sync();
        foreach (KeyValuePair<string, PrefabAdjust> pair in map)
        {
            Entries e;
            if (Bound.TryGetValue(pair.Key, out e))
            {
                Write(e, pair.Value);
            }
        }

        ModSettings.Adjustments.Value = string.Empty;
        _config.Save();
        { var returnedAt348 = map.Count; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.ImportLegacy: returns {returnedAt348} prefab(s) moved into their own sections (line 348)"); return returnedAt348; }
    }

    internal static Dictionary<string, PrefabAdjust> ParseLegacy(string text)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.ParseLegacy(text={text})");
        var map = new Dictionary<string, PrefabAdjust>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(text))
        {
            foreach (string entry in text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.IsNullOrWhiteSpace(entry)) continue;

                int colon = entry.IndexOf(':');
                string name = colon > 0 ? entry.Substring(0, colon).Trim() : "";
                if (name.Length == 0)
                {
                    ModLog.Warn(
                        "PrefabAdjustments: ignoring '" + entry.Trim() + "' (expected 'prefab: shift=x,y,z ...').");
                    continue;
                }

                var adj = new PrefabAdjust();
                string[] tokens = entry.Substring(colon + 1)
                    .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (string token in tokens)
                    ParseToken(name, token, adj);

                if (!adj.IsEmpty) map[name] = adj;
            }
        }

        { var returnedAt384 = map; if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.ParseLegacy: returns {returnedAt384.Count} prefab(s) (line 384)"); return returnedAt384; }
    }

    private static void ParseToken(string prefab, string token, PrefabAdjust adj)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.ParseToken(prefab={prefab}, token={token})");
        int eq = token.IndexOf('=');
        Vector3 v;

        if (eq <= 0 || !TryParseVector(token.Substring(eq + 1), out v))
        {
            ModLog.Warn(
                "PrefabAdjustments: ignoring '" + token + "' for " + prefab + " (expected key=x,y,z).");
            { if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.ParseToken:399", 2d, $"SnapAdjustments.ParseToken: returns - '{token}' of {prefab} is not key=x,y,z (line 399)"); return; }
        }

        string key = token.Substring(0, eq).Trim().ToLowerInvariant();

        if (key == "shift")
        {
            adj.Shift = v;
        }
        else if (key == "grow")
        {
            adj.Grow = v;
        }
        else
        {
            int index;
            if (SnapLayout.TryFindPoint(key, out index))
            {
                adj.Points[index] = v;
            }
            else
            {
                ModLog.Warn(
                    "PrefabAdjustments: unknown key '" + key + "' for " + prefab +
                    " (use shift, grow, or p1..p" + SnapLayout.Points.Length + ").");
            }
        }
    }

    private static bool TryParseVector(string csv, out Vector3 v)
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.TryParseVector", 2d, $"SnapAdjustments.TryParseVector(csv={csv})");
        v = Vector3.zero;

        string[] parts = csv.Split(',');
        if (parts.Length != 3) { if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.TryParseVector:430", 2d, $"SnapAdjustments.TryParseVector: returns false - '{csv}' has {parts.Length} part(s), not 3 (line 430)"); return false; }

        float x, y, z;
        if (!TryParseFloat(parts[0], out x) ||
            !TryParseFloat(parts[1], out y) ||
            !TryParseFloat(parts[2], out z))
            { if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.TryParseVector:436", 2d, $"SnapAdjustments.TryParseVector: returns false - '{csv}' holds a part that is not a number (line 436)"); return false; }

        v = new Vector3(x, y, z);
        { if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.TryParseVector:439", 2d, $"SnapAdjustments.TryParseVector: returns true for '{csv}' (line 439)"); return true; }
    }

    private static bool TryParseFloat(string s, out float value)
    {
        if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.TryParseFloat", 2d, $"SnapAdjustments.TryParseFloat(s={s})");
        { var returnedAt445 = float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value); if (RuleLog.IsOn()) ModLog.Every("SnapAdjustments.TryParseFloat:445", 2d, $"SnapAdjustments.TryParseFloat: returns {returnedAt445} for '{s}' (line 445)"); return returnedAt445; }
    }

    private static string Csv(Vector3 v)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Csv(v={v})");
        { var returnedAt451 = Num(v.x) + "," + Num(v.y) + "," + Num(v.z); if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Csv: returns {returnedAt451} (line 451)"); return returnedAt451; }
    }

    /// <summary>Invariant-culture number with at most 4 decimals and no "-0".</summary>
    internal static string Num(float f)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Num(f={f})");
        if (f == 0f) f = 0f; // turns -0 into +0
        { var returnedAt459 = f.ToString("0.####", CultureInfo.InvariantCulture); if (RuleLog.IsOn()) ModLog.Verbose($"SnapAdjustments.Num: returns {returnedAt459} (line 459)"); return returnedAt459; }
    }
}
