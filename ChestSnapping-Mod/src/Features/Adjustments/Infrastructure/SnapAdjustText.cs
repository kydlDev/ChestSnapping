// SnapAdjustText.cs - The text side of the saved adjustments (split out of SnapAdjustments, release ...

using System;
using System.Collections.Generic;
using System.Globalization;
using ChestSnapping.Core;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping;

/// <summary>
///     The text side of the saved adjustments (split out of SnapAdjustments, release gate G04): reads the old
///     single-line [Offsets] PrefabAdjustments text and writes numbers the same way everywhere (invariant culture, no
///     "-0").
/// </summary>
internal static class SnapAdjustText
{
    internal static Dictionary<string, PrefabAdjust> ParseLegacy(string text)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.ParseLegacy(text={text})");
        }

        var map = new Dictionary<string, PrefabAdjust>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(text))
        {
            foreach (string entry in text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.IsNullOrWhiteSpace(entry))
                {
                    continue;
                }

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
                {
                    ParseToken(name, token, adj);
                }

                if (!adj.IsEmpty)
                {
                    map[name] = adj;
                }
            }
        }

        {
            Dictionary<string, PrefabAdjust> returnedAt384 = map;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SnapAdjustText.ParseLegacy: returns {returnedAt384.Count} prefab(s) (line 64)");
            }

            return returnedAt384;
        }
    }

    private static void ParseToken(string prefab, string token, PrefabAdjust adj)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.ParseToken(prefab={prefab}, token={token})");
        }

        int eq = token.IndexOf('=');
        Vector3 v;

        if (eq <= 0 || !TryParseVector(token.Substring(eq + 1), out v))
        {
            ModLog.Warn(
                "PrefabAdjustments: ignoring '" + token + "' for " + prefab + " (expected key=x,y,z).");
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapAdjustText.ParseToken:399", RuleLog.StatusSeconds,
                        $"SnapAdjustText.ParseToken: returns - '{token}' of {prefab} is not key=x,y,z (line 89)");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("SnapAdjustText.ParseToken:92", RuleLog.StatusSeconds,
                            $"SnapAdjustText.ParseToken: returns (line 92) - inputs (prefab={prefab}, token={token}, " +
                            $"adj={adj})");
                    }

                    return;
                }
            }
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
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustText.TryParseVector", RuleLog.StatusSeconds,
                $"SnapAdjustText.TryParseVector(csv={csv})");
        }

        v = Vector3.zero;

        string[] parts = csv.Split(',');
        if (parts.Length != 3)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapAdjustText.TryParseVector:430", RuleLog.StatusSeconds,
                    $"SnapAdjustText.TryParseVector: returns false - '{csv}' has {parts.Length} part(s), not 3 (line " +
                    $"430)");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapAdjustText.TryParseVector:141", RuleLog.StatusSeconds,
                        $"SnapAdjustText.TryParseVector: returns false (line 141) - inputs (csv={csv})");
                }

                return false;
            }
        }

        float x, y, z;
        if (!TryParseFloat(parts[0], out x) ||
            !TryParseFloat(parts[1], out y) ||
            !TryParseFloat(parts[2], out z))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapAdjustText.TryParseVector:436", RuleLog.StatusSeconds,
                    $"SnapAdjustText.TryParseVector: returns false - '{csv}' holds a part that is not a number (line " +
                    $"436)");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapAdjustText.TryParseVector:156", RuleLog.StatusSeconds,
                        $"SnapAdjustText.TryParseVector: returns false (line 156) - inputs (csv={csv})");
                }

                return false;
            }
        }

        v = new Vector3(x, y, z);
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapAdjustText.TryParseVector:439", RuleLog.StatusSeconds,
                    $"SnapAdjustText.TryParseVector: returns true for '{csv}' (line 164)");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapAdjustText.TryParseVector:167", RuleLog.StatusSeconds,
                        $"SnapAdjustText.TryParseVector: returns true (line 167) - inputs (csv={csv})");
                }

                return true;
            }
        }
    }

    private static bool TryParseFloat(string s, out float value)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustText.TryParseFloat", RuleLog.StatusSeconds, $"SnapAdjustText.TryParseFloat(s={s})");
        }

        {
            bool returnedAt445 = float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapAdjustText.TryParseFloat:445", RuleLog.StatusSeconds,
                    $"SnapAdjustText.TryParseFloat: returns {returnedAt445} for '{s}' (line 183)");
            }

            return returnedAt445;
        }
    }

    internal static string Csv(Vector3 v)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.Csv(v={v})");
        }

        {
            string returnedAt451 = Num(v.x) + "," + Num(v.y) + "," + Num(v.z);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SnapAdjustText.Csv: returns {returnedAt451} (line 201)");
            }

            return returnedAt451;
        }
    }

    /// <summary>Invariant-culture number with at most 4 decimals and no "-0".</summary>
    internal static string Num(float f)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.Num(f={f})");
        }

        if (f == 0f)
        {
            f = 0f; // turns -0 into +0
        }

        {
            string returnedAt459 = f.ToString("0.####", CultureInfo.InvariantCulture);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SnapAdjustText.Num: returns {returnedAt459} (line 225)");
            }

            return returnedAt459;
        }
    }
}
