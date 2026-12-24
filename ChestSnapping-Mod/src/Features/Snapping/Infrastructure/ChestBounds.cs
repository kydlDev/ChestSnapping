// ChestBounds.cs - Where a chest's snap points go: its solid bounds, the visible body box, the positions.

using System.Collections.Generic;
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
    internal static void SyncVisibleBox(Transform root, string prefabName, bool needsNoBox = false)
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

            if (!needsNoBox) // a chest of this prefab was measured in this refresh
            {
                EnsureVisibleBox(root, prefabName);
            }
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
                $"ChestBounds.SyncVisibleBox: {prefabName} wants the visible box {wanted}, box present {box != null}");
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
                    $"ChestBounds.TryComputePositions: returns false - inputs (root={root}, prefabName={prefabName})");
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
                $"ChestBounds.TryGetLocalBounds(root={root}): measuring with the visible-mesh setting of the prefab");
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
        Matrix4x4 worldToRoot = root.worldToLocalMatrix;
        bool found = CollectColliders(root, worldToRoot, ref bounds);
        if (!found)
        {
            found = CollectMeshes(root, worldToRoot, ref bounds);
        }
        else if (forceVisible ?? SnapAdjustments.VisibleBoundsOn(PrefabNames.StripClone(root.gameObject.name)))
        {
            SnapBoundsMath.EncapsulateVisibleMeshes(root, worldToRoot, ref bounds, ref found);
        }
        else
        {
            // the colliders alone are the box: visible meshes are switched off for this prefab
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.TryGetLocalBounds:290", RuleLog.StatusSeconds,
                $"ChestBounds.TryGetLocalBounds: returns {found} - inputs (root={root}, forceVisible={forceVisible})");
        }

        return found;
    }

    /// <summary>Folds every solid collider (not the hidden body box) into <paramref name="bounds" />.</summary>
    private static bool CollectColliders(Transform root, Matrix4x4 worldToRoot, ref Bounds bounds)
    {
        bool found = false;
        foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
        {
            // The body box of a prefab whose Visible Bounds was just switched off is inactive: skip it.
            bool hiddenBox = col != null && col.gameObject.name == VisibleBoxName && !col.gameObject.activeInHierarchy;
            Vector3 center = Vector3.zero, size = Vector3.zero;
            bool usable = col != null && !col.isTrigger && !hiddenBox &&
                          SnapBoundsMath.TryGetColliderBox(col, out center, out size);
            if (usable)
            {
                SnapBoundsMath.Encapsulate(ref bounds, ref found, worldToRoot * col.transform.localToWorldMatrix,
                    center, size);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.CollectColliders", RuleLog.StatusSeconds,
                $"ChestBounds.CollectColliders: returns {found} (root={root})");
        }

        return found;
    }

    /// <summary>
    ///     Fallback for prefabs without colliders: folds every mesh (not our debug spheres) into the bounds.
    /// </summary>
    private static bool CollectMeshes(Transform root, Matrix4x4 worldToRoot, ref Bounds bounds)
    {
        bool found = false;
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = mf.sharedMesh;
            if (mesh != null && mf.gameObject.name != SnapMarkers.MarkerName)
            {
                SnapBoundsMath.Encapsulate(ref bounds, ref found, worldToRoot * mf.transform.localToWorldMatrix,
                    mesh.bounds.center, mesh.bounds.size);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.CollectMeshes", RuleLog.StatusSeconds,
                $"ChestBounds.CollectMeshes: returns {found} (root={root})");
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
        Bounds solid = default;
        int layer = 0;
        bool onSnapLayer = false;
        bool measured = SnapAdjustments.VisibleBoundsOn(prefabName) && root.Find(VisibleBoxName) == null &&
                        MeasureSolid(root, out solid, out layer, out onSnapLayer);
        if (measured)
        {
            Bounds all = solid;
            bool foundAll = true;
            SnapBoundsMath.EncapsulateVisibleMeshes(root, root.worldToLocalMatrix, ref all, ref foundAll);
            if (SticksOut(all, solid) || !onSnapLayer)
            {
                // The game only finds snap points of pieces whose colliders are on the piece layers
                // (Piece.GetSnapPoints). Pots keep their colliders on the default layer, so their points were never
                // found and the ghost hung 0.2 m in the air; the box carries the piece layer for them.
                AddBodyBox(root, prefabName, all, onSnapLayer ? layer : LayerMask.NameToLayer("piece"));
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.EnsureVisibleBox:669", RuleLog.StatusSeconds,
                $"ChestBounds.EnsureVisibleBox: returns - inputs (root={root}, prefabName={prefabName}, " +
                $"measured={measured})");
        }
    }

    /// <summary>The solid colliders' box, the layer of the first one and whether any is on a snap layer.</summary>
    private static bool MeasureSolid(Transform root, out Bounds solid, out int layer, out bool onSnapLayer)
    {
        solid = default;
        bool found = false;
        layer = root.gameObject.layer;
        int snapMask = LayerMask.GetMask("piece", "piece_nonsolid");
        onSnapLayer = false;
        Matrix4x4 worldToRoot = root.worldToLocalMatrix;
        foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
        {
            Vector3 center, size;
            if (col == null || col.isTrigger || !SnapBoundsMath.TryGetColliderBox(col, out center, out size))
            {
                continue;
            }

            layer = found ? layer : col.gameObject.layer;
            onSnapLayer |= (snapMask & (1 << col.gameObject.layer)) != 0;
            SnapBoundsMath.Encapsulate(ref solid, ref found, worldToRoot * col.transform.localToWorldMatrix, center,
                size);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.MeasureSolid", RuleLog.StatusSeconds,
                $"ChestBounds.MeasureSolid: returns {found} (layer={layer}, onSnapLayer={onSnapLayer})");
        }

        return found;
    }

    /// <summary>True when the visible meshes stick out of the colliders by more than 8 cm on any side.</summary>
    private static bool SticksOut(Bounds all, Bounds solid)
    {
        const float tolerance = 0.08f;
        Vector3 over = all.max - solid.max;
        Vector3 under = solid.min - all.min;
        bool sticksOut = Mathf.Max(Mathf.Max(over.x, over.y, over.z), Mathf.Max(under.x, under.y, under.z)) >
                         tolerance;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestBounds.SticksOut", RuleLog.StatusSeconds,
                $"ChestBounds.SticksOut: returns {sticksOut} (over={over}, under={under})");
        }

        return sticksOut;
    }

    /// <summary>Adds the body box child that covers the visible chest and resets the support colliders.</summary>
    private static void AddBodyBox(Transform root, string prefabName, Bounds all, int layer)
    {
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
