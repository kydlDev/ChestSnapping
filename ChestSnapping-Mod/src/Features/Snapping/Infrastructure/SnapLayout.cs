// SnapLayout.cs - The 14 snap points of a chest (their order, names and where they sit on the box).

using System;
using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Snapping.Infrastructure;

internal struct SnapDef : IEquatable<SnapDef>
{
    /// <summary>Two definitions are the same point when their localization keys match.</summary>
    /// <param name="other">The definition to compare with.</param>
    /// <returns>True when both have the same token key.</returns>
    public bool Equals(SnapDef other)
    {
        bool same = TokenKey == other.TokenKey;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapDef.Equals", RuleLog.StatusSeconds,
                $"SnapDef.Equals: returns {same} for {TokenKey} and {other.TokenKey}");
        }

        return same;
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        bool same = obj is SnapDef other && Equals(other);
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapDef.Equals(object)", RuleLog.StatusSeconds,
                $"SnapDef.Equals(object): returns {same} for {TokenKey}");
        }

        return same;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        int hash = TokenKey == null ? 0 : TokenKey.GetHashCode();
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapDef.GetHashCode", RuleLog.StatusSeconds,
                $"SnapDef.GetHashCode: returns {hash} for {TokenKey}");
        }

        return hash;
    }

    /// <summary>Localization key without the leading '$'.</summary>
    internal string TokenKey;

    internal string EnglishName;

    /// <summary>-1 / 0 / +1 per axis, multiplied with the bounds' half-size and added to the bounds' center.</summary>
    internal Vector3 Factor;

    /// <summary>GameObject name. The leading '$' makes the vanilla message translate it.</summary>
    internal string ObjectName;
}

/// <summary>
///     The 14 snap points, in the order Q/E cycles through them (vanilla starts at "auto", then goes 1, 2, 3 ... and
///     wraps back to auto): 4 bottom corners, 4 top corners, then Bottom / Top / Back / Front / Left / Right centers.
///     Orientation is from the chest's own point of view: Front = +Z (transform.forward), Right = +X, Left = -X. If a
///     modded chest was modelled facing the other way the Front/Back (and Left/Right) names are simply swapped - every
///     point still exists.
/// </summary>
internal static class SnapLayout
{
    private const int CornerCount = 8; // 2 sides x 2 depths x 2 levels

    internal static readonly SnapDef[] Points = Build();

    private static SnapDef[] Build()
    {
        var list = new List<SnapDef>();

        // Corners: bottom first, then top. Within a level: front-left, front-right, back-left, back-right. The bits of
        // i pick the side (1 = right), the depth (2 = back) and the level (4 = top).
        for (int i = 0; i < CornerCount; i++)
        {
            float x = (i & 1) == 0 ? -1f : 1f;
            float z = (i & 2) == 0 ? 1f : -1f;
            float y = (i & 4) == 0 ? -1f : 1f;
            string level = y < 0 ? "Bottom" : "Top";
            string depth = z > 0 ? "Front" : "Back";
            string side = x < 0 ? "Left" : "Right";
            list.Add(Make(level + " " + depth + " " + side, new Vector3(x, y, z)));
        }

        // Face centers.
        list.Add(Make("Bottom Center", new Vector3(0, -1, 0)));
        list.Add(Make("Top Center", new Vector3(0, 1, 0)));
        list.Add(Make("Back Center", new Vector3(0, 0, -1)));
        list.Add(Make("Front Center", new Vector3(0, 0, 1)));
        list.Add(Make("Left Center", new Vector3(-1, 0, 0)));
        list.Add(Make("Right Center", new Vector3(1, 0, 0)));

        SnapDef[] defs = list.ToArray();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapLayout.Build: returns {defs}");
        }

        return defs;
    }

    private static SnapDef Make(string english, Vector3 factor)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapLayout.Make(english={english}, factor={factor})");
        }

        string token = "chestsnap_" + english.ToLowerInvariant().Replace(' ', '_');
        return new SnapDef
        {
            EnglishName = english,
            TokenKey = token,
            ObjectName = "$" + token,
            Factor = factor
        };
    }

    /// <summary>Index into <see cref="Points" /> for a GameObject name like "$chestsnap_top_center", or -1.</summary>
    internal static int IndexOfObjectName(string objectName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapLayout.IndexOfObjectName", RuleLog.StatusSeconds,
                $"SnapLayout.IndexOfObjectName(objectName={objectName})");
        }

        int found = -1;
        for (int i = 0; found < 0 && i < Points.Length; i++)
        {
            found = string.Equals(Points[i].ObjectName, objectName, StringComparison.Ordinal) ? i : -1;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapLayout.IndexOfObjectName:118", RuleLog.StatusSeconds,
                $"SnapLayout.IndexOfObjectName: returns {found} - inputs (objectName={objectName})");
        }

        return found;
    }

    /// <summary>
    ///     Resolves "5", "p5", "top_front_left" or "Top Front Left" (case-insensitive) to an index into
    ///     <see cref="Points" />. Numbers are 1-based, matching the Q/E cycling order.
    /// </summary>
    internal static bool TryFindPoint(string key, out int index)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapLayout.TryFindPoint", RuleLog.StatusSeconds, $"SnapLayout.TryFindPoint(key={key})");
        }

        index = -1;
        if (!string.IsNullOrWhiteSpace(key))
        {
            string k = key.Trim();
            string digits = k.Length > 1 && (k[0] == 'p' || k[0] == 'P') ? k.Substring(1) : k;
            int number;
            if (int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            {
                bool inRange = number >= 1 && number <= Points.Length;
                index = inRange ? number - 1 : -1;
            }
            else
            {
                index = IndexOfEnglishName(k.Replace(' ', '_').Replace('-', '_'));
            }
        }

        bool found = index >= 0;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapLayout.TryFindPoint:199", RuleLog.StatusSeconds,
                $"SnapLayout.TryFindPoint: returns {found}, index {index} - inputs (key={key})");
        }

        return found;
    }

    /// <summary>Index of the point whose English name (spaces as underscores) equals the text, or -1.</summary>
    private static int IndexOfEnglishName(string normalized)
    {
        int found = -1;
        for (int i = 0; found < 0 && i < Points.Length; i++)
        {
            bool same = string.Equals(Points[i].EnglishName.Replace(' ', '_'), normalized,
                StringComparison.OrdinalIgnoreCase);
            found = same ? i : -1;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapLayout.IndexOfEnglishName", RuleLog.StatusSeconds,
                $"SnapLayout.IndexOfEnglishName: returns {found} (normalized={normalized})");
        }

        return found;
    }
}
