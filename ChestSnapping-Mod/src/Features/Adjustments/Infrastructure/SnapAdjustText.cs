// SnapAdjustText.cs - The text side of the saved adjustments (split out of SnapAdjustments, release ...

using System;
using System.Collections.Generic;
using System.Globalization;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Adjustments.Infrastructure;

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

        string[] entries = string.IsNullOrWhiteSpace(text)
            ? Array.Empty<string>()
            : text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string entry in entries)
        {
            string name;
            PrefabAdjust adj = ParseEntry(entry, out name);
            if (adj != null && !adj.IsEmpty)
            {
                map[name] = adj;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.ParseLegacy: returns {map.Count} prefab(s)");
        }

        return map;
    }

    /// <summary>Reads one "prefab: shift=x,y,z ..." entry; null (with a warning) when it has no prefab name.</summary>
    private static PrefabAdjust ParseEntry(string entry, out string name)
    {
        int colon = entry.IndexOf(':');
        name = colon > 0 ? entry.Substring(0, colon).Trim() : "";
        PrefabAdjust adj = null;
        if (string.IsNullOrWhiteSpace(entry))
        {
            name = "";
        }
        else if (name.Length == 0)
        {
            ModLog.Warn("PrefabAdjustments: ignoring '" + entry.Trim() + "' (expected 'prefab: shift=x,y,z ...').");
        }
        else
        {
            adj = new PrefabAdjust();
            string[] tokens = entry.Substring(colon + 1)
                .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                ParseToken(name, token, adj);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.ParseEntry: returns {(adj == null ? "null" : "an entry")} for '{name}'");
        }

        return adj;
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
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapAdjustText.ParseToken:92", RuleLog.StatusSeconds,
                    $"SnapAdjustText.ParseToken: returns - inputs (prefab={prefab}, token={token}, " +
                    $"adj={adj})");
            }

            return;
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
        float x = 0f, y = 0f, z = 0f;
        bool parsed = parts.Length == 3 &&
                      TryParseFloat(parts[0], out x) &&
                      TryParseFloat(parts[1], out y) &&
                      TryParseFloat(parts[2], out z);
        if (parsed)
        {
            v = new Vector3(x, y, z);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustText.TryParseVector:167", RuleLog.StatusSeconds,
                $"SnapAdjustText.TryParseVector: returns {parsed}, v={v} ({parts.Length} part(s)) - inputs " +
                $"(csv={csv})");
        }

        return parsed;
    }

    private static bool TryParseFloat(string s, out float value)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustText.TryParseFloat", RuleLog.StatusSeconds, $"SnapAdjustText.TryParseFloat(s={s})");
        }

        bool parsed = float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAdjustText.TryParseFloat:445", RuleLog.StatusSeconds,
                $"SnapAdjustText.TryParseFloat: returns {parsed} for '{s}'");
        }

        return parsed;
    }

    internal static string Csv(Vector3 v)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.Csv(v={v})");
        }

        string csv = Num(v.x) + "," + Num(v.y) + "," + Num(v.z);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.Csv: returns {csv}");
        }

        return csv;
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

        string text = f.ToString("0.####", CultureInfo.InvariantCulture);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapAdjustText.Num: returns {text}");
        }

        return text;
    }
}
