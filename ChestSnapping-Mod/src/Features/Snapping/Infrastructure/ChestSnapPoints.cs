// ChestSnapPoints.cs - Adds or removes snap points on this piece depending on the current config. With

using System;
using System.Collections.Generic;
using ChestSnapping.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping;

internal static class ChestSnapPoints
{
    private const string SnapTag = "snappoint"; // tag vanilla's Piece.GetSnapPoints looks for (direct children only)
    private const string NamePrefix = "$chestsnap_";
    private const string VisibleBoxName = "ChestSnapVisibleBox";

    private static readonly HashSet<string> WarnedPrefabs = new();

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
                ModLog.Every("ChestSnapPoints.Apply:25", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Apply: returns (line 32) - inputs (piece={piece}, refresh={refresh})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Apply:35", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Apply: returns (line 35) - inputs (piece={piece}, refresh={refresh})");
                }

                return;
            }
        }

        try
        {
            string prefabName = GetPrefabName(piece.gameObject);
            bool want = Wants(piece.gameObject);
            bool has = HasPoints(piece.transform);

            if (want && !has)
            {
                AddPoints(piece.transform, prefabName);
                ModLog.Verbose("ChestSnapPoints: added snap points to " + prefabName);
            }
            else if (want && refresh)
            {
                Reposition(piece.transform, prefabName);
            }
            else if (!want && has)
            {
                RemovePoints(piece.transform);
                ModLog.Verbose("ChestSnapPoints: removed snap points from " + prefabName);
            }
            else
            {
                // every other state needs no change
            }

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

    /// <summary>Should this object (prefab asset or instance) get snap points under the current config?</summary>
    internal static bool Wants(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Wants", RuleLog.StatusSeconds, $"ChestSnapPoints.Wants(go={go})");
        }

        {
            bool returnedAt68 = Source(go) != null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Wants:68", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Wants: returns {returnedAt68} (line 99)");
            }

            return returnedAt68;
        }
    }

    /// <summary>"default", "extra", "auto" or null (= no snap points).</summary>
    internal static string Source(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Source", RuleLog.StatusSeconds, $"ChestSnapPoints.Source(go={go})");
        }

        {
            string returnedAt75 = ModSettings.PrefabsOn ? Kind(go) : null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Source:75", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Source: returns {returnedAt75} (line 119)");
            }

            return returnedAt75;
        }
    }

    /// <summary>
    ///     Is this a chest the mod knows (built-in, extra list or auto-detected), whatever the feature switches say?
    ///     Used by stacking.
    /// </summary>
    internal static bool IsChest(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.IsChest", RuleLog.StatusSeconds, $"ChestSnapPoints.IsChest(go={go})");
        }

        {
            bool returnedAt82 = Kind(go) != null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.IsChest:82", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.IsChest: returns {returnedAt82} (line 142)");
            }

            return returnedAt82;
        }
    }

    /// <summary>
    ///     "default", "extra", "api" (registered by another mod), "auto" or null, from the prefab lists only (no
    ///     feature switch).
    /// </summary>
    private static string Kind(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.Kind", RuleLog.StatusSeconds, $"ChestSnapPoints.Kind(go={go})");
        }

        string name = GetPrefabName(go);

        if (PrefabSets.Excluded.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Kind:91", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Kind: returns null (line 167) - inputs (go={go})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Kind:170", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Kind: returns null (line 170) - inputs (go={go})");
                }

                return null;
            }
        }

        if (PrefabSets.ExtraSet.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Kind:93", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Kind: returns \"extra\" (line 178) - inputs (go={go})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Kind:181", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Kind: returns \"extra\" (line 181) - inputs (go={go})");
                }

                return "extra";
            }
        }

        if (PrefabSets.Included.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Kind:94", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Kind: returns \"default\" (line 189) - inputs (go={go})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Kind:192", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Kind: returns \"default\" (line 192) - inputs (go={go})");
                }

                return "default";
            }
        }

        if (ChestSnappingApi.Contains(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Kind:95", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Kind: returns \"api\" (line 200) - inputs (go={go})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Kind:203", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Kind: returns \"api\" (line 203) - inputs (go={go})");
                }

                return "api";
            }
        }

        if (ModSettings.AutoDetectContainers.Value && IsPlainContainer(go))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Kind:97", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Kind: returns \"auto\" (line 211) - inputs (go={go})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Kind:214", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Kind: returns \"auto\" (line 214) - inputs (go={go})");
                }

                return "auto";
            }
        }

        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Kind:99", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Kind: returns null (line 221) - inputs (go={go})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Kind:224", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Kind: returns null (line 224) - inputs (go={go})");
                }

                return null;
            }
        }
    }

    /// <summary>A Container on the root that is not a ship/cart (those have containers too).</summary>
    internal static bool IsPlainContainer(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.IsPlainContainer", RuleLog.StatusSeconds,
                $"ChestSnapPoints.IsPlainContainer(go={go})");
        }

        return go.GetComponent<Container>() != null
               && go.GetComponent<Ship>() == null
               && go.GetComponent<Vagon>() == null;
    }

    internal static string GetPrefabName(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.GetPrefabName", RuleLog.StatusSeconds,
                $"ChestSnapPoints.GetPrefabName(go={go})");
        }

        {
            string returnedAt114 = PrefabNames.StripClone(go.name);
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.GetPrefabName:114", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.GetPrefabName: returns {returnedAt114} (line 253)");
            }

            return returnedAt114;
        }
    }

    // ---------------------------------------------------------------- add / move / remove

    internal static bool HasPoints(Transform root)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.HasPoints", RuleLog.StatusSeconds, $"ChestSnapPoints.HasPoints(root={root})");
        }

        {
            bool returnedAt122 = CountPoints(root) > 0;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.HasPoints:122", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.HasPoints: returns {returnedAt122} (line 274)");
            }

            return returnedAt122;
        }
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

        {
            int returnedAt132 = n;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.CountPoints:132", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.CountPoints: returns {returnedAt132} (line 303)");
            }

            return returnedAt132;
        }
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

        EnsureVisibleBox(root, prefabName);

        Vector3[] positions;
        if (!TryComputePositions(root, prefabName, out positions))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.AddPoints:150", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.AddPoints: returns (line 341) - inputs (root={root}, prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.AddPoints:344", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.AddPoints: returns (line 344) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return;
            }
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

        SyncVisibleBox(root, prefabName);
        Vector3[] positions;
        if (!TryComputePositions(root, prefabName, out positions))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.Reposition:170", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.Reposition: returns (line 376) - inputs (root={root}, prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.Reposition:379", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.Reposition: returns (line 379) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return;
            }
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

    /// <summary>
    ///     After a Visible Bounds setting changed: adds the body box when the prefab now wants it, takes it away when
    ///     it does not.
    /// </summary>
    private static void SyncVisibleBox(Transform root, string prefabName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.SyncVisibleBox", RuleLog.StatusSeconds,
                $"ChestSnapPoints.SyncVisibleBox(root={root}, prefabName={prefabName})");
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
            ModLog.Every("ChestSnapPoints.SyncVisibleBox:done", RuleLog.StatusSeconds,
                $"ChestSnapPoints.SyncVisibleBox: {prefabName} wants the visible box {wanted}, box " +
                $"present {box != null}");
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
            if (child.name == VisibleBoxName)
            {
                Object.Destroy(child.gameObject);
                ResetSupportColliders(root);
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

    // ---------------------------------------------------------------- positions

    private static bool TryComputePositions(Transform root, string prefabName, out Vector3[] positions)
    {
        positions = null;

        Bounds bounds;
        if (!TryGetLocalBounds(root, out bounds))
        {
            if (WarnedPrefabs.Add(prefabName))
            {
                ModLog.Warn("ChestSnapPoints: no colliders or meshes found on '" + prefabName +
                            "', cannot place snap points on it.");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.TryComputePositions:475", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.TryComputePositions: returns false (line 475) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return false;
            }
        }

        positions = ComputePositions(bounds, SnapAdjustments.Active(prefabName));
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.TryComputePositions:216", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.TryComputePositions: returns true (line 483) - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.TryComputePositions:487", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.TryComputePositions: returns true (line 487) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return true;
            }
        }
    }

    /// <summary>
    ///     Final local position of each of the 14 points: the box corner/face-center from the bounds, after the
    ///     prefab's shift and grow, plus any extra offset for that single point.
    /// </summary>
    internal static Vector3[] ComputePositions(Bounds bounds, PrefabAdjust adj)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.ComputePositions", RuleLog.StatusSeconds,
                $"ChestSnapPoints.ComputePositions(bounds={bounds}, adj={adj})");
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

        {
            Vector3[] returnedAt246 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.ComputePositions:246", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.ComputePositions: returns {returnedAt246} (line 531)");
            }

            return returnedAt246;
        }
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
            ModLog.Every("ChestSnapPoints.TryGetLocalBounds.settings", RuleLog.StatusSeconds,
                $"ChestSnapPoints.TryGetLocalBounds(root={root}): measuring with the visible-mesh setting of the " +
                $"prefab");
        }

        {
            bool returnedAt257 = TryGetLocalBounds(root, out bounds, null);
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.TryGetLocalBounds.settings:257", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.TryGetLocalBounds: returns {returnedAt257} for {root} (line 559)");
            }

            return returnedAt257;
        }
    }

    /// <summary>
    ///     The same, with the visible-mesh part forced on or off (null = what the settings say for this prefab); the
    ///     lab tests compare both.
    /// </summary>
    internal static bool TryGetLocalBounds(Transform root, out Bounds bounds, bool? forceVisible)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.TryGetLocalBounds", RuleLog.StatusSeconds,
                $"ChestSnapPoints.TryGetLocalBounds(root={root}, forceVisible={forceVisible})");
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

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.TryGetLocalBounds:276", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.TryGetLocalBounds: returns true (line 615) - inputs (root={root})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("ChestSnapPoints.TryGetLocalBounds:618", RuleLog.StatusSeconds,
                            $"ChestSnapPoints.TryGetLocalBounds: returns true (line 618) - inputs (root={root}, " +
                            $"forceVisible={forceVisible})");
                    }

                    return true;
                }
            }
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

        {
            bool returnedAt290 = found;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.TryGetLocalBounds:290", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.TryGetLocalBounds: returns {returnedAt290} (line 644)");
            }

            return returnedAt290;
        }
    }

    /// <summary>
    ///     Some chests have a collider far smaller than the chest you see (the Grausten chest: the lid is not in it),
    ///     so chests were placed into each other and a chest on top of it had no support within reach (the game
    ///     destroyed it). When the visible closed meshes stick out of the colliders by more than 8 cm, one box collider
    ///     that covers the visible chest is added (same layer as the chest's own colliders); it is removed again with
    ///     the snap points.
    /// </summary>
    private static void EnsureVisibleBox(Transform root, string prefabName)
    {
        if (!SnapAdjustments.VisibleBoundsOn(prefabName))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.EnsureVisibleBox:328", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.EnsureVisibleBox: returns (line 665) - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.EnsureVisibleBox:669", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.EnsureVisibleBox: returns (line 669) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return;
            }
        }

        if (root.Find(VisibleBoxName) != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("ChestSnapPoints.EnsureVisibleBox:329", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.EnsureVisibleBox: returns (line 677) - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.EnsureVisibleBox:681", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.EnsureVisibleBox: returns (line 681) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return;
            }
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
                ModLog.Every("ChestSnapPoints.EnsureVisibleBox:347", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.EnsureVisibleBox: returns (line 722) - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.EnsureVisibleBox:726", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.EnsureVisibleBox: returns (line 726) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return;
            }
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
                ModLog.Every("ChestSnapPoints.EnsureVisibleBox:356", RuleLog.StatusSeconds,
                    $"ChestSnapPoints.EnsureVisibleBox: returns (line 743) - inputs (root={root}, " +
                    $"prefabName={prefabName})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ChestSnapPoints.EnsureVisibleBox:747", RuleLog.StatusSeconds,
                        $"ChestSnapPoints.EnsureVisibleBox: returns (line 747) - inputs (root={root}, " +
                        $"prefabName={prefabName})");
                }

                return;
            }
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
        ModLog.Verbose("ChestSnapPoints: " + prefabName +
                       " has a collider smaller than the chest you see - added a body box " +
                       all.size.ToString("0.00"));
    }

    /// <summary>
    ///     WearNTear caches its colliders: make it read them again so the new (or removed) box counts for the support
    ///     check.
    /// </summary>
    private static void ResetSupportColliders(Transform root)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ChestSnapPoints.ResetSupportColliders", RuleLog.StatusSeconds,
                $"ChestSnapPoints.ResetSupportColliders(root={root})");
        }

        WearNTear wear = root.GetComponent<WearNTear>();
        if (wear != null)
        {
            Traverse.Create(wear).Field("m_colliders").SetValue(null);
        }
    }
}
