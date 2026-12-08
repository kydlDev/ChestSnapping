// PrefabNames.cs - Pure helpers for the prefab-name lists of the config (comma separated, ...

using System;
using System.Collections.Generic;
using ChestSnapping.Core;

namespace ChestSnapping;

/// <summary>
///     Pure helpers for the prefab-name lists of the config (comma separated, case-insensitive). No game types.
/// </summary>
internal static class PrefabNames
{
    private const string CloneSuffix = "(Clone)";

    /// <summary>Splits a comma / semicolon separated list into a case-insensitive set; blanks are dropped.</summary>
    /// <param name="csv">The config text, may be null or empty.</param>
    /// <returns>The trimmed, distinct names (never null).</returns>
    internal static HashSet<string> Parse(string csv)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PrefabNames.Parse", RuleLog.StatusSeconds, $"PrefabNames.Parse(csv={csv})");
        }

        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(csv))
        {
            {
                HashSet<string> returnedAt21 = set;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("PrefabNames.Parse:31", RuleLog.StatusSeconds,
                        $"PrefabNames.Parse: returns {returnedAt21} (line 31)");
                }

                return returnedAt21;
            }
        }

        foreach (string part in csv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string name = part.Trim();
            if (name.Length > 0)
            {
                set.Add(name);
            }
        }

        {
            HashSet<string> returnedAt33 = set;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("PrefabNames.Parse:51", RuleLog.StatusSeconds,
                    $"PrefabNames.Parse: returns {returnedAt33} (line 51)");
            }

            return returnedAt33;
        }
    }

    /// <summary>The prefab name of a GameObject name: "piece_chest_wood(Clone)" becomes "piece_chest_wood".</summary>
    /// <param name="objectName">The GameObject name.</param>
    /// <returns>The name without the "(Clone)" suffix.</returns>
    internal static string StripClone(string objectName)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PrefabNames.StripClone", RuleLog.StatusSeconds,
                $"PrefabNames.StripClone(objectName={objectName})");
        }

        if (objectName == null)
        {
            {
                string returnedAt44 = string.Empty;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("PrefabNames.StripClone:44", RuleLog.StatusSeconds,
                        $"PrefabNames.StripClone: returns {returnedAt44} (line 75)");
                }

                return returnedAt44;
            }
        }

        return objectName.EndsWith(CloneSuffix, StringComparison.Ordinal)
            ? objectName.Substring(0, objectName.Length - CloneSuffix.Length)
            : objectName;
    }

    /// <summary>Appends a name to a list text ("a, b" + "c" gives "a, b, c").</summary>
    /// <param name="csv">The current list text.</param>
    /// <param name="name">The name to add.</param>
    /// <returns>The new list text.</returns>
    internal static string Append(string csv, string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PrefabNames.Append(csv={csv}, name={name})");
        }

        {
            string returnedAt59 = string.IsNullOrWhiteSpace(csv) ? name : csv.TrimEnd(',', ' ') + ", " + name;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"PrefabNames.Append: returns {returnedAt59} (line 102)");
            }

            return returnedAt59;
        }
    }

    /// <summary>Removes a name (case-insensitive) from a list text.</summary>
    /// <param name="csv">The current list text.</param>
    /// <param name="name">The name to remove.</param>
    /// <returns>The new list text, names joined with ", ".</returns>
    internal static string Remove(string csv, string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"PrefabNames.Remove(csv={csv}, name={name})");
        }

        var kept = new List<string>();
        if (!string.IsNullOrEmpty(csv))
        {
            foreach (string part in csv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string p = part.Trim();
                if (p.Length > 0 && !string.Equals(p, name, StringComparison.OrdinalIgnoreCase))
                {
                    kept.Add(p);
                }
            }
        }

        {
            string returnedAt82 = string.Join(", ", kept.ToArray());
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"PrefabNames.Remove: returns {returnedAt82} (line 137)");
            }

            return returnedAt82;
        }
    }
}
