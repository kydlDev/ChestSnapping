// AdjustmentKeys.cs - Pure naming rules of the per-prefab adjustments: which config section and which ...

using System;
using System.Collections.Generic;
using ChestSnapping.Core;

namespace ChestSnapping.Features.Adjustments.Domain;

/// <summary>
///     Pure naming rules of the per-prefab adjustments: which config section and which entry names hold which value,
///     and how the list of adjusted prefabs ([Offsets] AdjustedPrefabs) is read and edited. No game types, so the unit
///     tests reach all of it. Every adjusted prefab has its own section "Offsets - &lt;prefab&gt;" with these entries:
///     Shift X / Y / Z, Grow X / Y / Z and for each snap point "Point N &lt;name&gt; X / Y / Z" (N = 1-14, the Q / E
///     cycling order).
/// </summary>
internal static class AdjustmentKeys
{
    /// <summary>The start of every section name that holds the values of one prefab.</summary>
    internal const string SectionPrefix = "Offsets - ";

    /// <summary>The longest prefab name that is accepted (a config section name stays readable).</summary>
    internal const int MaxNameLength = 80;

    /// <summary>The entry of a prefab section that switches the visible-mesh box on or off for that prefab.</summary>
    internal const string VisibleBoundsKey = "Visible Bounds";

    private static readonly char[] AxisNames = { 'X', 'Y', 'Z' };
    private static readonly char[] Forbidden = { '[', ']', '=', ',', ';', '\n', '\r', '\t', '\\' };

    /// <summary>The config section of a prefab: "Offsets - piece_chest_wood".</summary>
    /// <param name="prefab">The prefab name.</param>
    /// <returns>The section name.</returns>
    internal static string SectionOf(string prefab)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.SectionOf", RuleLog.StatusSeconds,
                $"AdjustmentKeys.SectionOf(prefab={prefab})");
        }

        string section = SectionPrefix + (prefab ?? string.Empty).Trim();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.SectionOf:34", RuleLog.StatusSeconds,
                $"AdjustmentKeys.SectionOf: returns {section}");
        }

        return section;
    }

    /// <summary>The prefab a section belongs to.</summary>
    /// <param name="section">A config section name.</param>
    /// <returns>The prefab name, or null when the section is not an adjustment section.</returns>
    internal static string PrefabOf(string section)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.PrefabOf", RuleLog.StatusSeconds,
                $"AdjustmentKeys.PrefabOf(section={section})");
        }

        if (section == null || !section.StartsWith(SectionPrefix, StringComparison.Ordinal) ||
            section.Length == SectionPrefix.Length)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.PrefabOf:45", RuleLog.StatusSeconds,
                    $"AdjustmentKeys.PrefabOf: returns null - '{section}' is not an adjustment section");
            }

            return null;
        }

        string prefab = section.Substring(SectionPrefix.Length).Trim();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.PrefabOf:48", RuleLog.StatusSeconds,
                $"AdjustmentKeys.PrefabOf: returns {prefab}");
        }

        return prefab;
    }

    /// <summary>The entry name of one axis of a group value: "Shift X", "Grow Z".</summary>
    /// <param name="group">"Shift" or "Grow".</param>
    /// <param name="axis">0 = X, 1 = Y, 2 = Z.</param>
    /// <returns>The entry name.</returns>
    internal static string AxisKey(string group, int axis)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.AxisKey", RuleLog.StatusSeconds,
                $"AdjustmentKeys.AxisKey(group={group}, axis={axis})");
        }

        string key = group + " " + AxisNames[Math.Max(0, Math.Min(2, axis))];
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.AxisKey:58", RuleLog.StatusSeconds,
                $"AdjustmentKeys.AxisKey: returns {key}");
        }

        return key;
    }

    /// <summary>The entry name of one axis of one snap point: "Point 5 Top Back Left X".</summary>
    /// <param name="index">The point's index, 0-based (the entry says index + 1, like the console commands).</param>
    /// <param name="pointName">The point's English name ("Top Back Left").</param>
    /// <param name="axis">0 = X, 1 = Y, 2 = Z.</param>
    /// <returns>The entry name.</returns>
    internal static string PointKey(int index, string pointName, int axis)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.PointKey", RuleLog.StatusSeconds,
                $"AdjustmentKeys.PointKey(index={index}, pointName={pointName}, axis={axis})");
        }

        string key = "Point " + (index + 1) + " " + pointName + " " +
                     AxisNames[Math.Max(0, Math.Min(2, axis))];
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.PointKey:68", RuleLog.StatusSeconds,
                $"AdjustmentKeys.PointKey: returns {key}");
        }

        return key;
    }

    /// <summary>
    ///     Can this text be the name of an adjusted prefab? A name is a single word without the characters a config
    ///     section or list cannot hold.
    /// </summary>
    /// <param name="name">The text a player typed.</param>
    /// <returns>True when it can be added.</returns>
    internal static bool IsValidName(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.IsValidName", RuleLog.StatusSeconds,
                $"AdjustmentKeys.IsValidName(name={name})");
        }

        string n = name == null ? string.Empty : name.Trim();
        bool valid = n.Length > 0 && n.Length <= MaxNameLength && n.IndexOfAny(Forbidden) < 0 && n.IndexOf(' ') < 0;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.IsValidName:79", RuleLog.StatusSeconds,
                $"AdjustmentKeys.IsValidName: returns {valid} for '{n}' (length {n.Length}, " +
                $"max {MaxNameLength}) (line 79)");
        }

        return valid;
    }

    /// <summary>
    ///     The prefabs of the list entry, in the order they were added; invalid names and repeats (any letter case) are
    ///     dropped.
    /// </summary>
    /// <param name="csv">The text of [Offsets] AdjustedPrefabs, may be null.</param>
    /// <returns>The names (never null).</returns>
    internal static List<string> ParseList(string csv)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.ParseList", RuleLog.StatusSeconds, $"AdjustmentKeys.ParseList(csv={csv})");
        }

        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(csv))
        {
            foreach (string part in csv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string name = part.Trim();
                if (IsValidName(name) && seen.Add(name))
                {
                    names.Add(name);
                }
            }
        }

        string listed = string.Join(", ", names.ToArray());
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.ParseList:101", RuleLog.StatusSeconds,
                $"AdjustmentKeys.ParseList: returns {names.Count} name(s): {listed}");
        }

        return names;
    }

    /// <summary>The list text for these names: "a, b, c".</summary>
    /// <param name="names">The names.</param>
    /// <returns>The text for the config entry.</returns>
    internal static string JoinList(IEnumerable<string> names)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.JoinList", RuleLog.StatusSeconds, $"AdjustmentKeys.JoinList(names={names})");
        }

        string joined = string.Join(", ", new List<string>(names ?? new string[0]).ToArray());
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.JoinList:111", RuleLog.StatusSeconds,
                $"AdjustmentKeys.JoinList: returns '{joined}'");
        }

        return joined;
    }

    /// <summary>
    ///     The list text with the name added at the end (nothing changes when it is invalid or already in the list).
    /// </summary>
    /// <param name="csv">The current list text.</param>
    /// <param name="name">The prefab to add.</param>
    /// <returns>The new list text.</returns>
    internal static string AddName(string csv, string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.AddName", RuleLog.StatusSeconds,
                $"AdjustmentKeys.AddName(csv={csv}, name={name})");
        }

        List<string> names = ParseList(csv);
        string n = name == null ? string.Empty : name.Trim();
        if (IsValidName(n) && !names.Exists(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase)))
        {
            names.Add(n);
        }

        string joined = JoinList(names);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.AddName:125", RuleLog.StatusSeconds,
                $"AdjustmentKeys.AddName: returns '{joined}' after adding '{n}'");
        }

        return joined;
    }

    /// <summary>The list text without the name (any letter case).</summary>
    /// <param name="csv">The current list text.</param>
    /// <param name="name">The prefab to remove.</param>
    /// <returns>The new list text.</returns>
    internal static string RemoveName(string csv, string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.RemoveName", RuleLog.StatusSeconds,
                $"AdjustmentKeys.RemoveName(csv={csv}, name={name})");
        }

        List<string> names = ParseList(csv);
        names.RemoveAll(x => string.Equals(x, (name ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
        string joined = JoinList(names);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.RemoveName:138", RuleLog.StatusSeconds,
                $"AdjustmentKeys.RemoveName: returns '{joined}' after removing '{name}'");
        }

        return joined;
    }
}
