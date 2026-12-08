using System;
using System.Collections.Generic;
using ChestSnapping.Core;

namespace ChestSnapping;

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
            RuleLog.Every("AdjustmentKeys.SectionOf", 2d, $"AdjustmentKeys.SectionOf(prefab={prefab})");
        }

        {
            string returnedAt34 = SectionPrefix + (prefab ?? string.Empty).Trim();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.SectionOf:34", 2d,
                    $"AdjustmentKeys.SectionOf: returns {returnedAt34} (line 43)");
            }

            return returnedAt34;
        }
    }

    /// <summary>The prefab a section belongs to.</summary>
    /// <param name="section">A config section name.</param>
    /// <returns>The prefab name, or null when the section is not an adjustment section.</returns>
    internal static string PrefabOf(string section)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.PrefabOf", 2d, $"AdjustmentKeys.PrefabOf(section={section})");
        }

        if (section == null || !section.StartsWith(SectionPrefix, StringComparison.Ordinal) ||
            section.Length == SectionPrefix.Length)
        {
            {
                string returnedAt45 = null;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("AdjustmentKeys.PrefabOf:45", 2d,
                        $"AdjustmentKeys.PrefabOf: returns null - '{section}' is not an adjustment section (line 68)");
                }

                return returnedAt45;
            }
        }

        {
            string returnedAt48 = section.Substring(SectionPrefix.Length).Trim();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.PrefabOf:48", 2d,
                    $"AdjustmentKeys.PrefabOf: returns {returnedAt48} (line 80)");
            }

            return returnedAt48;
        }
    }

    /// <summary>The entry name of one axis of a group value: "Shift X", "Grow Z".</summary>
    /// <param name="group">"Shift" or "Grow".</param>
    /// <param name="axis">0 = X, 1 = Y, 2 = Z.</param>
    /// <returns>The entry name.</returns>
    internal static string AxisKey(string group, int axis)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.AxisKey", 2d, $"AdjustmentKeys.AxisKey(group={group}, axis={axis})");
        }

        {
            string returnedAt58 = group + " " + AxisNames[Math.Max(0, Math.Min(2, axis))];
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.AxisKey:58", 2d,
                    $"AdjustmentKeys.AxisKey: returns {returnedAt58} (line 103)");
            }

            return returnedAt58;
        }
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
            RuleLog.Every("AdjustmentKeys.PointKey", 2d,
                $"AdjustmentKeys.PointKey(index={index}, pointName={pointName}, axis={axis})");
        }

        {
            string returnedAt68 = "Point " + (index + 1) + " " + pointName + " " +
                                  AxisNames[Math.Max(0, Math.Min(2, axis))];
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.PointKey:68", 2d,
                    $"AdjustmentKeys.PointKey: returns {returnedAt68} (line 129)");
            }

            return returnedAt68;
        }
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
            RuleLog.Every("AdjustmentKeys.IsValidName", 2d, $"AdjustmentKeys.IsValidName(name={name})");
        }

        string n = name == null ? string.Empty : name.Trim();
        bool valid = n.Length > 0 && n.Length <= MaxNameLength && n.IndexOfAny(Forbidden) < 0 && n.IndexOf(' ') < 0;
        {
            bool returnedAt79 = valid;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.IsValidName:79", 2d,
                    $"AdjustmentKeys.IsValidName: returns {returnedAt79} for '{n}' (length {n.Length}, " +
                    $"max {MaxNameLength}) (line 79)");
            }

            return returnedAt79;
        }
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
            RuleLog.Every("AdjustmentKeys.ParseList", 2d, $"AdjustmentKeys.ParseList(csv={csv})");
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

        {
            List<string> returnedAt101 = names;
            string listed = string.Join(", ", returnedAt101.ToArray());
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.ParseList:101", 2d,
                    $"AdjustmentKeys.ParseList: returns {returnedAt101.Count} name(s): {listed} (line 197)");
            }

            return returnedAt101;
        }
    }

    /// <summary>The list text for these names: "a, b, c".</summary>
    /// <param name="names">The names.</param>
    /// <returns>The text for the config entry.</returns>
    internal static string JoinList(IEnumerable<string> names)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.JoinList", 2d, $"AdjustmentKeys.JoinList(names={names})");
        }

        {
            string returnedAt111 = string.Join(", ", new List<string>(names ?? new string[0]).ToArray());
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.JoinList:111", 2d,
                    $"AdjustmentKeys.JoinList: returns '{returnedAt111}' (line 219)");
            }

            return returnedAt111;
        }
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
            RuleLog.Every("AdjustmentKeys.AddName", 2d, $"AdjustmentKeys.AddName(csv={csv}, name={name})");
        }

        List<string> names = ParseList(csv);
        string n = name == null ? string.Empty : name.Trim();
        if (IsValidName(n) && !names.Exists(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase)))
        {
            names.Add(n);
        }

        {
            string returnedAt125 = JoinList(names);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.AddName:125", 2d,
                    $"AdjustmentKeys.AddName: returns '{returnedAt125}' after adding '{n}' (line 251)");
            }

            return returnedAt125;
        }
    }

    /// <summary>The list text without the name (any letter case).</summary>
    /// <param name="csv">The current list text.</param>
    /// <param name="name">The prefab to remove.</param>
    /// <returns>The new list text.</returns>
    internal static string RemoveName(string csv, string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdjustmentKeys.RemoveName", 2d, $"AdjustmentKeys.RemoveName(csv={csv}, name={name})");
        }

        List<string> names = ParseList(csv);
        names.RemoveAll(x => string.Equals(x, (name ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
        {
            string returnedAt138 = JoinList(names);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AdjustmentKeys.RemoveName:138", 2d,
                    $"AdjustmentKeys.RemoveName: returns '{returnedAt138}' after removing '{name}' (line 276)");
            }

            return returnedAt138;
        }
    }
}
