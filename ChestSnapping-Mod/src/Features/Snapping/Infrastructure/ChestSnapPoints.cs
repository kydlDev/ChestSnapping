// ChestSnapPoints.cs - Adds or removes snap points on this piece depending on the current config. With

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Features.Snapping.Infrastructure;

internal static class ChestSnapPoints
{
    private const string SnapTag = "snappoint"; // tag vanilla's Piece.GetSnapPoints looks for (direct children only)
    private const string NamePrefix = "$chestsnap_";

    /// The list the game keeps of every loaded piece (searching the scene for them takes much longer).
    private static readonly List<Piece> Loaded =
        AccessTools.StaticFieldRefAccess<List<Piece>>(typeof(Piece), "s_allPieces");

    /// The points of every piece that has them, in the order of SnapLayout.Points; gone with the piece.
    private static readonly ConditionalWeakTable<Piece, Transform[]> Held = new();

    // ---------------------------------------------------------------- public API

    /// <summary>
    ///     Adds or removes snap points on this piece depending on the current config. With <paramref name="memory" />
    ///     (a refresh after a config change) points that already exist are also moved to match the adjustments.
    /// </summary>
    internal static void Apply(Piece piece, RefreshMemory memory = null)
    {
        if (piece == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Apply:35", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Apply: returns - inputs (piece={piece}, refresh={memory != null})");
            }

            return;
        }

        try
        {
            if (memory == null)
            {
                Place(piece);
            }
            else
            {
                Update(piece, memory.Of(piece));
            }
        }
        catch (Exception e)
        {
            ModLog.Warn("ChestSnapPoints: could not update snap points on " + piece.name + ": " + e);
        }
    }

    /// A piece that just appeared: its points are added when its prefab wants them.
    private static void Place(Piece piece)
    {
        string prefabName = ChestIdentity.GetPrefabName(piece.gameObject);
        bool want = ChestIdentity.Wants(piece.gameObject);
        ApplyState(piece, prefabName, want, Has(piece, true));
        ShowMarkers(piece, want);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Place", RuleLog.StatusSeconds,
                $"ChestSnapPoints.Place: {prefabName}, wanted {want}");
        }
    }

    /// A piece in a refresh: its points are moved, added or removed to match the settings of now.
    private static void Update(Piece piece, PrefabFacts facts)
    {
        bool has = Has(piece, facts.Wanted);
        if (facts.Wanted && has)
        {
            Reposition(piece, facts);
        }
        else
        {
            ApplyState(piece, facts.Name, facts.Wanted, has);
        }

        ShowMarkers(piece, facts.Wanted);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Update", RuleLog.StatusSeconds,
                $"ChestSnapPoints.Update: {facts.Name}, wanted {facts.Wanted}, had points {has}");
        }
    }

    private static void ShowMarkers(Piece piece, bool want)
    {
        if (want && SnapMarkers.Enabled)
        {
            SnapMarkers.Sync(piece.transform);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.ShowMarkers", RuleLog.StatusSeconds,
                $"ChestSnapPoints.ShowMarkers: wanted {want}, markers on {SnapMarkers.Enabled}");
        }
    }

    /// <summary>
    ///     Adds or removes the points so they match <paramref name="want" />; every other state is a no-op.
    /// </summary>
    private static void ApplyState(Piece piece, string prefabName, bool want, bool has)
    {
        if (want && !has)
        {
            AddPoints(piece, prefabName);
            ModLog.Verbose("ChestSnapPoints: added snap points to " + prefabName);
        }
        else if (!want && has)
        {
            RemovePoints(piece.transform);
            Held.Remove(piece);
            ModLog.Verbose("ChestSnapPoints: removed snap points from " + prefabName);
        }
        else
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ChestSnapPoints.ApplyState: no change for {prefabName} (want={want}, has={has})");
            }
        }
    }

    /// <summary>Re-evaluates every loaded piece (used after config changes).</summary>
    internal static void RefreshAll()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.RefreshAll", RuleLog.StatusSeconds,
                $"ChestSnapPoints.RefreshAll: {Loaded.Count} loaded piece(s) checked");
        }

        var memory = new RefreshMemory(); // every prefab is worked out once per refresh, not once per piece
        for (int i = Loaded.Count - 1; i >= 0; i--)
        {
            Apply(Loaded[i], memory);
        }
    }

    // ---------------------------------------------------------------- add / move / remove

    /// Has this piece our points? Known from the table; the names of its children are read only when asked to look (a
    /// copied chest brings its points along).
    private static bool Has(Piece piece, bool look)
    {
        bool has = Held.TryGetValue(piece, out _);
        if (!has && look && HasPoints(piece.transform))
        {
            Remember(piece);
            has = true;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Has", RuleLog.StatusSeconds,
                $"ChestSnapPoints.Has: returns {has} for {piece.name} (look={look})");
        }

        return has;
    }

    /// Puts the points found under the piece into the table.
    private static void Remember(Piece piece)
    {
        var points = new Transform[SnapLayout.Points.Length];
        foreach (Transform child in piece.transform)
        {
            int index = PointIndex(child);
            if (index >= 0)
            {
                points[index] = child;
            }
        }

        Held.Add(piece, points);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChestSnapPoints.Remember: {piece.name} brought its {points.Length} snap point(s) along");
        }
    }

    internal static bool HasPoints(Transform root)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.HasPoints", RuleLog.StatusSeconds, $"ChestSnapPoints.HasPoints(root={root})");
        }

        bool hasPoints = false;
        for (int i = root.childCount - 1; i >= 0 && !hasPoints; i--) // our points are the last children
        {
            hasPoints = root.GetChild(i).name.StartsWith(NamePrefix, StringComparison.Ordinal);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.HasPoints:122", RuleLog.StatusSeconds,
                $"ChestSnapPoints.HasPoints: returns {hasPoints}");
        }

        return hasPoints;
    }

    /// <summary>How many of our snap points hang directly under this root.</summary>
    internal static int CountPoints(Transform root)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.CountPoints", RuleLog.StatusSeconds,
                $"ChestSnapPoints.CountPoints(root={root})");
        }

        int n = 0;
        for (int i = 0; i < root.childCount; i++)
        {
            if (root.GetChild(i).name.StartsWith(NamePrefix, StringComparison.Ordinal))
            {
                n++;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.CountPoints:132", RuleLog.StatusSeconds,
                $"ChestSnapPoints.CountPoints: returns {n}");
        }

        return n;
    }

    /// <summary>
    ///     Index into <see cref="SnapLayout.Points" /> if this transform is one of our snap points, else -1.
    /// </summary>
    internal static int PointIndex(Transform t)
    {
        string name = t.name; // every read of a name makes a new text
        int index = name.StartsWith(NamePrefix, StringComparison.Ordinal) ? SnapLayout.IndexOfObjectName(name) : -1;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.PointIndex", RuleLog.StatusSeconds,
                $"ChestSnapPoints.PointIndex: returns {index} for {name}");
        }

        return index;
    }

    private static void AddPoints(Piece piece, string prefabName)
    {
        Transform root = piece.transform;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.AddPoints", RuleLog.StatusSeconds,
                $"ChestSnapPoints.AddPoints(root={root}, prefabName={prefabName})");
        }

        ChestBounds.EnsureVisibleBox(root, prefabName);

        Vector3[] positions;
        if (!ChestBounds.TryComputePositions(root, prefabName, out positions))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.AddPoints:344", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.AddPoints: returns - inputs (root={root}, prefabName={prefabName})");
            }

            return;
        }

        var points = new Transform[SnapLayout.Points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            var go = new GameObject(SnapLayout.Points[i].ObjectName);
            go.tag = SnapTag;

            Transform t = go.transform;
            t.SetParent(root, false);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            t.localPosition = positions[i];
            points[i] = t;
        }

        Held.Add(piece, points);
    }

    /// <summary>Moves the existing snap points of a chest to where the current adjustments say they belong.</summary>
    private static void Reposition(Piece piece, PrefabFacts facts)
    {
        Transform root = piece.transform;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Reposition", RuleLog.StatusSeconds,
                $"ChestSnapPoints.Reposition(root={root}, prefabName={facts.Name})");
        }

        ChestBounds.SyncVisibleBox(root, facts.Name, facts.NoBox);
        Vector3[] positions = facts.Positions;
        if (positions == null && !ChestBounds.TryComputePositions(root, facts.Name, out positions))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Reposition:379", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Reposition: returns - inputs (root={root}, prefabName={facts.Name})");
            }

            return;
        }

        if (facts.Positions == null)
        {
            facts.Keep(positions, root.Find(ChestBounds.VisibleBoxName) != null);
        }

        Transform[] points;
        Held.TryGetValue(piece, out points);
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] != null)
            {
                points[i].localPosition = positions[i];
            }
        }
    }

    private static void RemovePoints(Transform root)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.RemovePoints", RuleLog.StatusSeconds,
                $"ChestSnapPoints.RemovePoints(root={root})");
        }

        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform child = root.GetChild(i);
            if (child.name == ChestBounds.VisibleBoxName)
            {
                Object.Destroy(child.gameObject);
                ChestBounds.ResetSupportColliders(root);
                continue;
            }

            if (!child.name.StartsWith(NamePrefix, StringComparison.Ordinal))
            {
                continue;
            }

            // Destroy() is deferred to end of frame; un-tag first so Piece.GetSnapPoints ignores it immediately.
            child.gameObject.tag = "Untagged";
            Object.Destroy(child.gameObject);
        }
    }
}
