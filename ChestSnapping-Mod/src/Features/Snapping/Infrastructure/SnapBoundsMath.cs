// SnapBoundsMath.cs - The box arithmetic under ChestSnapPoints (split out of it, release gate G04): ...

using System;
using ChestSnapping.Core;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping;

/// <summary>
///     The box arithmetic under ChestSnapPoints (split out of it, release gate G04): the box of one collider and
///     growing a bounds by a collider or by the visible meshes of a chest.
/// </summary>
internal static class SnapBoundsMath
{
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
            if (mr == null || !mr.enabled)
            {
                continue;
            }

            string name = mr.gameObject.name;
            if (name == SnapMarkers.MarkerName || name.IndexOf("open", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                continue;
            }

            bool active = true;
            for (Transform t = mr.transform; t != null && t != root.parent; t = t.parent)
            {
                if (!t.gameObject.activeSelf)
                {
                    active = false;
                    break;
                }
            }

            if (!active)
            {
                continue;
            }

            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                continue;
            }

            Encapsulate(ref bounds, ref found, worldToRoot * mf.transform.localToWorldMatrix,
                mf.sharedMesh.bounds.center, mf.sharedMesh.bounds.size);
        }
    }

    internal static bool TryGetColliderBox(Collider col, out Vector3 center, out Vector3 size)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapBoundsMath.TryGetColliderBox", RuleLog.StatusSeconds,
                $"SnapBoundsMath.TryGetColliderBox(col={col})");
        }

        var box = col as BoxCollider;
        if (box != null)
        {
            center = box.center;
            size = box.size;
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapBoundsMath.TryGetColliderBox:388", RuleLog.StatusSeconds,
                        $"SnapBoundsMath.TryGetColliderBox: returns true (line 84) - inputs (col={col})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("SnapBoundsMath.TryGetColliderBox:87", RuleLog.StatusSeconds,
                            $"SnapBoundsMath.TryGetColliderBox: returns true (line 87) - inputs (col={col})");
                    }

                    return true;
                }
            }
        }

        var sphere = col as SphereCollider;
        if (sphere != null)
        {
            center = sphere.center;
            size = Vector3.one * (sphere.radius * 2f);
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapBoundsMath.TryGetColliderBox:396", RuleLog.StatusSeconds,
                        $"SnapBoundsMath.TryGetColliderBox: returns true (line 100) - inputs (col={col})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("SnapBoundsMath.TryGetColliderBox:103", RuleLog.StatusSeconds,
                            $"SnapBoundsMath.TryGetColliderBox: returns true (line 103) - inputs (col={col})");
                    }

                    return true;
                }
            }
        }

        var capsule = col as CapsuleCollider;
        if (capsule != null)
        {
            float d = capsule.radius * 2f;
            float h = Mathf.Max(capsule.height, d);
            center = capsule.center;
            // direction: 0 = X axis, 1 = Y axis, otherwise Z axis
            size = new Vector3(d, d, h);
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
                // the Z axis (direction 2) keeps the default size
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapBoundsMath.TryGetColliderBox:408", RuleLog.StatusSeconds,
                        $"SnapBoundsMath.TryGetColliderBox: returns true (line 120) - inputs (col={col})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("SnapBoundsMath.TryGetColliderBox:123", RuleLog.StatusSeconds,
                            $"SnapBoundsMath.TryGetColliderBox: returns true (line 123) - inputs (col={col})");
                    }

                    return true;
                }
            }
        }

        var mc = col as MeshCollider;
        if (mc != null && mc.sharedMesh != null)
        {
            center = mc.sharedMesh.bounds.center;
            size = mc.sharedMesh.bounds.size;
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapBoundsMath.TryGetColliderBox:416", RuleLog.StatusSeconds,
                        $"SnapBoundsMath.TryGetColliderBox: returns true (line 136) - inputs (col={col})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("SnapBoundsMath.TryGetColliderBox:139", RuleLog.StatusSeconds,
                            $"SnapBoundsMath.TryGetColliderBox: returns true (line 139) - inputs (col={col})");
                    }

                    return true;
                }
            }
        }

        center = Vector3.zero;
        size = Vector3.zero;
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapBoundsMath.TryGetColliderBox:421", RuleLog.StatusSeconds,
                    $"SnapBoundsMath.TryGetColliderBox: returns false (line 149) - inputs (col={col})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("SnapBoundsMath.TryGetColliderBox:152", RuleLog.StatusSeconds,
                        $"SnapBoundsMath.TryGetColliderBox: returns false (line 152) - inputs (col={col})");
                }

                return false;
            }
        }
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

        for (int i = 0; i < 8; i++)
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
