// ChestBounds.cs - Where a chest's snap points go: its solid bounds, the visible body box, the positions.

using System.Collections.Generic;
using ChestSnapping.Core;
using ChestSnapping.Features.Adjustments.Infrastructure;
using ChestSnapping.Features.Snapping.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Features.Snapping.Infrastructure;

/// <summary>Measures a chest (solid and visible bounds) and computes its 14 snap point positions.</summary>
internal static class ChestBounds
{
    internal const string VisibleBoxName = "ChestSnapVisibleBox";

    private static readonly HashSet<string> WarnedPrefabs = new();

    /// <summary>
    ///     After a Visible Bounds setting changed: adds the body box when the prefab now wants it, takes it away when
    ///     it does not.
    /// </summary>
    internal static void SyncVisibleBox(Transform root, string prefabName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.SyncVisibleBox", RuleLog.StatusSeconds,
                $"ChestBounds.SyncVisibleBox(root={root}, prefabName={prefabName})");
        }

        bool wanted = SnapAdjustments.VisibleBoundsOn(prefabName);
        Transform box = root.Find(VisibleBoxName);
        if (wanted)
        {
            if (box != null && !box.gameObject.activeSelf)
            {
                Object.Destroy(box.gameObject);
                box.name = VisibleBoxName + "Old";
            }

            EnsureVisibleBox(root, prefabName);
        }
        else if (box != null)
        {
            box.gameObject.SetActive(false); // Destroy() is deferred; inactive at once, so the bounds below ignore it
            Object.Destroy(box.gameObject);
            ResetSupportColliders(root);
        }
        else
        {
            // no stale box: nothing to remove
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.SyncVisibleBox:done", RuleLog.StatusSeconds,
                $"ChestBounds.SyncVisibleBox: {prefabName} wants the visible box {wanted}, box " +
                $"present {box != null}");
        }
    }


    // ---------------------------------------------------------------- positions

    internal static bool TryComputePositions(Transform root, string prefabName, out Vector3[] positions)
    {
        positions = null;

        Bounds bounds;
        if (!TryGetLocalBounds(root, out bounds))
        {
            if (WarnedPrefabs.Add(prefabName))
            {
                ModLog.Warn("ChestBounds: no colliders or meshes found on '" + prefabName +
                            "', cannot place snap points on it.");
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestBounds.TryComputePositions:475", RuleLog.StatusSeconds,
                    $"ChestBounds.TryComputePositions: returns false - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            return positions != null;
        }

        positions = ComputePositions(bounds, SnapAdjustments.Active(prefabName));
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.TryComputePositions:487", RuleLog.StatusSeconds,
                $"ChestBounds.TryComputePositions: returns {positions != null} - inputs (root={root}, " +
                $"prefabName={prefabName})");
        }

        return positions != null;
    }

    /// <summary>
    ///     Final local position of each of the 14 points: the box corner/face-center from the bounds, after the
    ///     prefab's shift and grow, plus any extra offset for that single point.
    /// </summary>
    internal static Vector3[] ComputePositions(Bounds bounds, PrefabAdjust adj)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.ComputePositions", RuleLog.StatusSeconds,
                $"ChestBounds.ComputePositions(bounds={bounds}, adj={adj})");
        }

        Vector3 center = bounds.center;
        Vector3 extents = bounds.extents;

        if (adj != null)
        {
            center += adj.Shift;
            extents = Vector3.Max(extents + adj.Grow, Vector3.zero);
        }

        var result = new Vector3[SnapLayout.Points.Length];
        for (int i = 0; i < result.Length; i++)
        {
            Vector3 p = center + Vector3.Scale(extents, SnapLayout.Points[i].Factor);

            Vector3 extra;
            if (adj != null && adj.Points.TryGetValue(i, out extra))
            {
                p += extra;
            }

            result[i] = p;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.ComputePositions:246", RuleLog.StatusSeconds,
                $"ChestBounds.ComputePositions: returns {result}");
        }

        return result;
    }

    // ---------------------------------------------------------------- bounds

    /// <summary>
    ///     Axis-aligned bounds of the object's solid colliders, expressed in the ROOT's local space (so it is
    ///     independent of where/how the chest is currently placed). Falls back to mesh bounds if the prefab has no
    ///     non-trigger colliders.
    /// </summary>
    internal static bool TryGetLocalBounds(Transform root, out Bounds bounds)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.TryGetLocalBounds.settings", RuleLog.StatusSeconds,
                $"ChestBounds.TryGetLocalBounds(root={root}): measuring with the visible-mesh setting of the " +
                $"prefab");
        }

        bool found = TryGetLocalBounds(root, out bounds, null);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.TryGetLocalBounds.settings:257", RuleLog.StatusSeconds,
                $"ChestBounds.TryGetLocalBounds: returns {found} for {root}");
        }

        return found;
    }

    /// <summary>
    ///     The same, with the visible-mesh part forced on or off (null = what the settings say for this prefab); the
    ///     lab tests compare both.
    /// </summary>
    internal static bool TryGetLocalBounds(Transform root, out Bounds bounds, bool? forceVisible)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.TryGetLocalBounds", RuleLog.StatusSeconds,
                $"ChestBounds.TryGetLocalBounds(root={root}, forceVisible={forceVisible})");
        }

        bounds = default;
        bool found = false;
        Matrix4x4 worldToRoot = root.worldToLocalMatrix;

        foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
        {
            if (col == null || col.isTrigger)
            {
                continue;
            }

            if (col.gameObject.name == VisibleBoxName && !col.gameObject.activeInHierarchy)
            {
                continue; // the body box of a prefab whose Visible Bounds was just switched off
            }

            Vector3 center, size;
            if (!SnapBoundsMath.TryGetColliderBox(col, out center, out size))
            {
                continue;
            }

            SnapBoundsMath.Encapsulate(ref bounds, ref found, worldToRoot * col.transform.localToWorldMatrix, center,
                size);
        }

        if (found)
        {
            if (forceVisible ?? SnapAdjustments.VisibleBoundsOn(PrefabNames.StripClone(root.gameObject.name)))
            {
                SnapBoundsMath.EncapsulateVisibleMeshes(root, worldToRoot, ref bounds, ref found);
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestBounds.TryGetLocalBounds:618", RuleLog.StatusSeconds,
                    $"ChestBounds.TryGetLocalBounds: returns {found} - inputs (root={root}, " +
                    $"forceVisible={forceVisible})");
            }

            return found;
        }

        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.gameObject.name == SnapMarkers.MarkerName)
            {
                continue; // our own debug spheres
            }

            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                continue;
            }

            SnapBoundsMath.Encapsulate(ref bounds, ref found, worldToRoot * mf.transform.localToWorldMatrix,
                mesh.bounds.center, mesh.bounds.size);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.TryGetLocalBounds:290", RuleLog.StatusSeconds,
                $"ChestBounds.TryGetLocalBounds: returns {found}");
        }

        return found;
    }

    /// <summary>
    ///     Some chests have a collider far smaller than the chest you see (the Grausten chest: the lid is not in it),
    ///     so chests were placed into each other and a chest on top of it had no support within reach (the game
    ///     destroyed it). When the visible closed meshes stick out of the colliders by more than 8 cm, one box collider
    ///     that covers the visible chest is added (same layer as the chest's own colliders); it is removed again with
    ///     the snap points.
    /// </summary>
    internal static void EnsureVisibleBox(Transform root, string prefabName)
    {
        if (!SnapAdjustments.VisibleBoundsOn(prefabName))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestBounds.EnsureVisibleBox:669", RuleLog.StatusSeconds,
                    $"ChestBounds.EnsureVisibleBox: returns - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            return;
        }

        if (root.Find(VisibleBoxName) != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestBounds.EnsureVisibleBox:681", RuleLog.StatusSeconds,
                    $"ChestBounds.EnsureVisibleBox: returns - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            return;
        }

        var solid = default(Bounds);
        bool found = false;
        int layer = root.gameObject.layer;
        int snapMask = LayerMask.GetMask("piece", "piece_nonsolid");
        bool onSnapLayer = false;
        Matrix4x4 worldToRoot = root.worldToLocalMatrix;
        foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
        {
            if (col == null || col.isTrigger)
            {
                continue;
            }

            Vector3 center, size;
            if (!SnapBoundsMath.TryGetColliderBox(col, out center, out size))
            {
                continue;
            }

            if (!found)
            {
                layer = col.gameObject.layer;
            }

            if ((snapMask & (1 << col.gameObject.layer)) != 0)
            {
                onSnapLayer = true;
            }

            SnapBoundsMath.Encapsulate(ref solid, ref found, worldToRoot * col.transform.localToWorldMatrix, center,
                size);
        }

        if (!found)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestBounds.EnsureVisibleBox:726", RuleLog.StatusSeconds,
                    $"ChestBounds.EnsureVisibleBox: returns - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            return;
        }

        Bounds all = solid;
        bool foundAll = true;
        SnapBoundsMath.EncapsulateVisibleMeshes(root, worldToRoot, ref all, ref foundAll);

        const float tolerance = 0.08f;
        bool sticksOut = all.max.x > solid.max.x + tolerance || all.max.y > solid.max.y + tolerance ||
                         all.max.z > solid.max.z + tolerance
                         || all.min.x < solid.min.x - tolerance || all.min.y < solid.min.y - tolerance ||
                         all.min.z < solid.min.z - tolerance;
        if (!sticksOut && onSnapLayer)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestBounds.EnsureVisibleBox:747", RuleLog.StatusSeconds,
                    $"ChestBounds.EnsureVisibleBox: returns - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            return;
        }

        // The game only finds snap points of pieces whose colliders are on the piece layers (Piece.GetSnapPoints). Pots
        // keep their colliders on the default layer, so their points were never found and the ghost hung 0.2 m in the
        // air; the box carries the piece layer for them.
        if (!onSnapLayer)
        {
            layer = LayerMask.NameToLayer("piece");
        }

        var go = new GameObject(VisibleBoxName);
        go.layer = layer;
        go.transform.SetParent(root, false);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = all.center;
        box.size = all.size;
        ResetSupportColliders(root);
        ModLog.Verbose("ChestBounds: " + prefabName +
                       " has a collider smaller than the chest you see - added a body box " +
                       all.size.ToString("0.00"));
    }

    /// <summary>
    ///     WearNTear caches its colliders: make it read them again so the new (or removed) box counts for the support
    ///     check.
    /// </summary>
    internal static void ResetSupportColliders(Transform root)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.ResetSupportColliders", RuleLog.StatusSeconds,
                $"ChestBounds.ResetSupportColliders(root={root})");
        }

        WearNTear wear = root.GetComponent<WearNTear>();
        if (wear != null)
        {
            Traverse.Create(wear).Field("m_colliders").SetValue(null);
        }
    }
}
