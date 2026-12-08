// ChestSnapPoints.cs - Adds or removes snap points on this piece depending on the current config. With

using System;
using ChestSnapping.Core;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Features.Snapping.Infrastructure;

internal static class ChestSnapPoints
{
    private const string SnapTag = "snappoint"; // tag vanilla's Piece.GetSnapPoints looks for (direct children only)
    private const string NamePrefix = "$chestsnap_";

    // ---------------------------------------------------------------- public API

    /// <summary>
    ///     Adds or removes snap points on this piece depending on the current config. With <paramref name="refresh" />
    ///     set, points that already exist are also moved to match the current adjustments (used after config changes).
    /// </summary>
    internal static void Apply(Piece piece, bool refresh = false)
    {
        if (piece == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Apply:35", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Apply: returns - inputs (piece={piece}, refresh={refresh})");
            }

            return;
        }

        try
        {
            string prefabName = ChestIdentity.GetPrefabName(piece.gameObject);
            bool want = ChestIdentity.Wants(piece.gameObject);
            bool has = HasPoints(piece.transform);

            ApplyState(piece.transform, prefabName, want, has, refresh);
            if (want && SnapMarkers.Enabled)
            {
                SnapMarkers.Sync(piece.transform);
            }
        }
        catch (Exception e)
        {
            ModLog.Warn("ChestSnapPoints: could not update snap points on " + piece.name + ": " + e);
        }
    }

    /// <summary>
    ///     Adds, moves or removes the points so they match <paramref name="want" />; every other state is a no-op.
    /// </summary>
    private static void ApplyState(Transform root, string prefabName, bool want, bool has, bool refresh)
    {
        if (want && !has)
        {
            AddPoints(root, prefabName);
            ModLog.Verbose("ChestSnapPoints: added snap points to " + prefabName);
        }
        else if (want && refresh)
        {
            Reposition(root, prefabName);
        }
        else if (!want && has)
        {
            RemovePoints(root);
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
        Piece[] pieces = Object.FindObjectsByType<Piece>(FindObjectsSortMode.None);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.RefreshAll", RuleLog.StatusSeconds,
                $"ChestSnapPoints.RefreshAll: {pieces.Length} loaded piece(s) checked");
        }

        foreach (Piece piece in pieces)
        {
            Apply(piece, true);
        }
    }

    // ---------------------------------------------------------------- add / move / remove

    internal static bool HasPoints(Transform root)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.HasPoints", RuleLog.StatusSeconds, $"ChestSnapPoints.HasPoints(root={root})");
        }

        bool hasPoints = CountPoints(root) > 0;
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
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.PointIndex", RuleLog.StatusSeconds, $"ChestSnapPoints.PointIndex(t={t})");
        }

        return t.name.StartsWith(NamePrefix, StringComparison.Ordinal)
            ? SnapLayout.IndexOfObjectName(t.name)
            : -1;
    }

    private static void AddPoints(Transform root, string prefabName)
    {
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
                    $"ChestSnapPoints.AddPoints: returns - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            return;
        }

        for (int i = 0; i < SnapLayout.Points.Length; i++)
        {
            var go = new GameObject(SnapLayout.Points[i].ObjectName);
            go.tag = SnapTag;

            Transform t = go.transform;
            t.SetParent(root, false);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            t.localPosition = positions[i];
        }
    }

    /// <summary>Moves the existing snap points of a chest to where the current adjustments say they belong.</summary>
    private static void Reposition(Transform root, string prefabName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Reposition", RuleLog.StatusSeconds,
                $"ChestSnapPoints.Reposition(root={root}, prefabName={prefabName})");
        }

        ChestBounds.SyncVisibleBox(root, prefabName);
        Vector3[] positions;
        if (!ChestBounds.TryComputePositions(root, prefabName, out positions))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Reposition:379", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Reposition: returns - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            return;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            int index = PointIndex(child);
            if (index >= 0)
            {
                child.localPosition = positions[index];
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
