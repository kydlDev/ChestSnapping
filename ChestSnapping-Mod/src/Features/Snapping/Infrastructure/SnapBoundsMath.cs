// SnapBoundsMath.cs - The box arithmetic under ChestSnapPoints (split out of it, release gate G04): ...

using System;
using ChestSnapping.Core;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Snapping.Infrastructure;

/// <summary>
///     The box arithmetic under ChestSnapPoints (split out of it, release gate G04): the box of one collider and
///     growing a bounds by a collider or by the visible meshes of a chest.
/// </summary>
internal static class SnapBoundsMath
{
    private const float Diameter = 2f; // a sphere's box is twice its radius on every axis
    private const int BoxCorners = 8;

    /// <summary>
    ///     Adds the meshes you actually see on a closed chest to the box: enabled, active (also every parent up to the
    ///     root), not the "open" lid and not our debug markers. Some chests (the Grausten chest) have a collider far
    ///     smaller than the visible chest, so chests snapped into each other.
    /// </summary>
    internal static void EncapsulateVisibleMeshes(Transform root, Matrix4x4 worldToRoot, ref Bounds bounds,
        ref bool found)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.EncapsulateVisibleMeshes", RuleLog.StatusSeconds,
                $"SnapBoundsMath.EncapsulateVisibleMeshes(root={root}, worldToRoot={worldToRoot}, bounds={bounds}, " +
                $"found={found})");
        }

        foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            MeshFilter mf = IsSeenOnClosedChest(mr, root) ? mr.GetComponent<MeshFilter>() : null;
            if (mf != null && mf.sharedMesh != null)
            {
                Encapsulate(ref bounds, ref found, worldToRoot * mf.transform.localToWorldMatrix,
                    mf.sharedMesh.bounds.center, mf.sharedMesh.bounds.size);
            }
        }
    }

    /// <summary>Enabled, not a debug marker, not an "open" lid and active all the way up to the root.</summary>
    private static bool IsSeenOnClosedChest(MeshRenderer mr, Transform root)
    {
        bool seen = mr != null && mr.enabled;
        if (seen)
        {
            string name = mr.gameObject.name;
            seen = name != SnapMarkers.MarkerName && name.IndexOf("open", StringComparison.OrdinalIgnoreCase) < 0 &&
                   ActiveUpTo(mr.transform, root.parent);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.IsSeenOnClosedChest", RuleLog.StatusSeconds,
                $"SnapBoundsMath.IsSeenOnClosedChest: returns {seen} (mr={mr})");
        }

        return seen;
    }

    /// <summary>
    ///     Every transform from <paramref name="start" /> up to (not including) <paramref name="stop" /> is active.
    /// </summary>
    private static bool ActiveUpTo(Transform start, Transform stop)
    {
        bool active = true;
        for (Transform t = start; active && t != null && t != stop; t = t.parent)
        {
            active = t.gameObject.activeSelf;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.ActiveUpTo", RuleLog.StatusSeconds,
                $"SnapBoundsMath.ActiveUpTo: returns {active} (start={start}, stop={stop})");
        }

        return active;
    }

    internal static bool TryGetColliderBox(Collider col, out Vector3 center, out Vector3 size)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.TryGetColliderBox", RuleLog.StatusSeconds,
                $"SnapBoundsMath.TryGetColliderBox(col={col})");
        }

        bool usable = true;
        switch (col)
        {
            case BoxCollider box:
                center = box.center;
                size = box.size;
                break;
            case SphereCollider sphere:
                center = sphere.center;
                size = Vector3.one * (sphere.radius * Diameter);
                break;
            case CapsuleCollider capsule:
                center = capsule.center;
                size = CapsuleSize(capsule);
                break;
            case MeshCollider mc when mc.sharedMesh != null:
                center = mc.sharedMesh.bounds.center;
                size = mc.sharedMesh.bounds.size;
                break;
            default:
                center = Vector3.zero;
                size = Vector3.zero;
                usable = false; // no usable collider shape (a mesh collider without a mesh included)
                break;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.TryGetColliderBox:87", RuleLog.StatusSeconds,
                $"SnapBoundsMath.TryGetColliderBox: returns {usable} - inputs (col={col})");
        }

        return usable;
    }

    /// <summary>The box around a capsule: direction 0 = X axis, 1 = Y axis, otherwise Z axis.</summary>
    private static Vector3 CapsuleSize(CapsuleCollider capsule)
    {
        float d = capsule.radius * Diameter;
        float h = Mathf.Max(capsule.height, d);
        var size = new Vector3(d, d, h);
        if (capsule.direction == 0)
        {
            size = new Vector3(h, d, d);
        }
        else if (capsule.direction == 1)
        {
            size = new Vector3(d, h, d);
        }
        else
        {
            // direction 2: the Z axis keeps the default size
        }


        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.CapsuleSize", RuleLog.StatusSeconds,
                $"SnapBoundsMath.CapsuleSize: returns {size} (direction={capsule.direction})");
        }

        return size;
    }

    /// <summary>Transforms the 8 corners of a local-space box by <paramref name="m" /> and grows the bounds.</summary>
    internal static void Encapsulate(ref Bounds bounds, ref bool found, Matrix4x4 m, Vector3 center, Vector3 size)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.Encapsulate", RuleLog.StatusSeconds,
                $"SnapBoundsMath.Encapsulate(bounds={bounds}, found={found}, m={m}, center={center}, size={size})");
        }

        Vector3 h = size * 0.5f;

        for (int i = 0; i < BoxCorners; i++)
        {
            Vector3 corner = center + new Vector3(
                (i & 1) == 0 ? -h.x : h.x,
                (i & 2) == 0 ? -h.y : h.y,
                (i & 4) == 0 ? -h.z : h.z);

            Vector3 p = m.MultiplyPoint3x4(corner);

            if (!found)
            {
                bounds = new Bounds(p, Vector3.zero);
                found = true;
            }
            else
            {
                bounds.Encapsulate(p);
            }
        }
    }
}
