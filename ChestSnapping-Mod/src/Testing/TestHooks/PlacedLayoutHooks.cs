// PlacedLayoutHooks.cs - TestLab hooks: check the overlap and the layout of the chests placed by the hooks.

using System;
using System.Collections.Generic;
using ChestSnapping.Core;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Testing.TestHooks;

/// <summary>Lab hooks that measure the chests the placement hooks put into the arena (overlap, neat layout).</summary>
internal static class PlacedLayoutHooks
{
    private const int StackedChests = 2; // chests #1 and #2 stand on the one below
    private const float MinStackRise = 0.1f;
    private const float LayoutTolerance = 0.06f; // how far a placed chest may be off the neat layout
    private const float GroundProbe = 0.3f;
    private static readonly int[] SameHeightIndexes = { 3, 4, 5, 6, 7 };
    private static readonly int[] SameDepthIndexes = { 3, 4 };
    private static readonly int[] SameWidthIndexes = { 6, 7 };

    private static List<GameObject> Placed => PlacedPieceHooks.Placed;

    /// <summary>
    ///     Largest overlap (m) between the VISIBLE closed meshes of the chests placed by the hooks (world boxes, so
    ///     only exact for quarter turns). A chest inside another one shows as a big number. Example "max overlap 0.012
    ///     (#1 x #2)".
    /// </summary>
    [TestHook("chestsnapping.placedVisibleOverlap")]
    internal static string PlacedVisibleOverlap()
    {
        var boxes = new List<Bounds>();
        foreach (GameObject go in Placed)
        {
            boxes.Add(VisibleBox(go));
        }

        float worst = 0f;
        string pair = "-";
        for (int i = 0; i < boxes.Count; i++)
        {
            for (int j = i + 1; j < boxes.Count; j++)
            {
                float depth = OverlapDepth(boxes[i], boxes[j]);
                if (depth > worst)
                {
                    worst = depth;
                    pair = "#" + i + " x #" + j;
                }
            }
        }

        string r = "max overlap " + worst.ToString("0.000") + " (" + pair + ")";
        ModLog.Verbose("ModTestHooks: placedVisibleOverlap " + r);
        return r;
    }

    /// <summary>The world box of the visible closed meshes of a piece (default box when there are none).</summary>
    private static Bounds VisibleBox(GameObject go)
    {
        var box = default(Bounds);
        bool any = false;
        MeshRenderer[] renderers = go != null
            ? go.GetComponentsInChildren<MeshRenderer>(false)
            : Array.Empty<MeshRenderer>();
        foreach (MeshRenderer mr in renderers)
        {
            bool seen = mr.enabled && mr.name.IndexOf("open", StringComparison.OrdinalIgnoreCase) < 0 &&
                        !mr.name.EndsWith("LOD");
            if (!seen)
            {
                continue;
            }

            if (any)
            {
                box.Encapsulate(mr.bounds);
            }
            else
            {
                box = mr.bounds;
                any = true;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PlacedLayoutHooks.VisibleBox: returns {box} (any={any}, go={go})");
        }

        return box;
    }

    /// <summary>How deep two boxes sit in each other (the smallest overlap over x, y, z); 0 when they do not.</summary>
    private static float OverlapDepth(Bounds first, Bounds second)
    {
        Vector3 a = first.size;
        Vector3 b = second.size;
        Vector3 d = first.center - second.center;
        float ox = (a.x + b.x) * 0.5f - Mathf.Abs(d.x);
        float oy = (a.y + b.y) * 0.5f - Mathf.Abs(d.y);
        float oz = (a.z + b.z) * 0.5f - Mathf.Abs(d.z);
        bool empty = a == Vector3.zero || b == Vector3.zero;
        bool apart = ox <= 0f || oy <= 0f || oz <= 0f;
        float depth = empty || apart ? 0f : Mathf.Min(ox, Mathf.Min(oy, oz));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PlacedLayoutHooks.OverlapDepth: returns {depth}");
        }

        return depth;
    }

    /// <summary>
    ///     Checks that the chests placed by the hooks form the neat layout the player expects (#0 base, #1 #2 stacked
    ///     on it,
    ///     #3 #4 side by side, #5 front to front, #6 #7 a row behind):
    ///     stacked ones above each other, side by side ones at the same height and depth, row ones at the same height
    ///     and across, and every piece resting on something (a ray down from its underside meets a collider within 0.25
    ///     m). Returns "layout ok" or the list of faults.
    /// </summary>
    [TestHook("chestsnapping.placedLayout")]
    internal static string PlacedLayout()
    {
        string r;
        if (Placed.Count < 8)
        {
            r = "need 8 placed chests, have " + Placed.Count;
        }
        else
        {
            var faults = new List<string>();
            AddStackFaults(faults);
            Vector3 b = Placed[0].transform.position;
            AddLineFaults(faults, SameHeightIndexes, b, p => p.y, "m off the height of #0");
            AddLineFaults(faults, SameDepthIndexes, b, p => p.z, "m out of line (depth) with #0");
            AddLineFaults(faults, SameWidthIndexes, b, p => p.x, "m out of line (across) with #0");
            AddFloatingFaults(faults);
            r = faults.Count == 0 ? "layout ok" : "layout faults: " + string.Join("; ", faults.ToArray());
        }

        ModLog.Verbose("ModTestHooks: placedLayout " + r);
        return r;
    }

    /// <summary>Each stacked chest must sit straight above the one below it.</summary>
    private static void AddStackFaults(List<string> faults)
    {
        for (int i = 1; i <= StackedChests; i++)
        {
            Vector3 d = Placed[i].transform.position - Placed[i - 1].transform.position;
            if (Mathf.Abs(d.x) > LayoutTolerance || Mathf.Abs(d.z) > LayoutTolerance || d.y < MinStackRise)
            {
                faults.Add("#" + i + " is not stacked straight on #" + (i - 1) + " (offset " + d.ToString("0.00") +
                           ")");
            }
        }
    }

    /// <summary>The listed chests must match chest #0 on one axis (picked by <paramref name="axis" />).</summary>
    private static void AddLineFaults(List<string> faults, IEnumerable<int> indexes, Vector3 basePos,
        Func<Vector3, float> axis, string what)
    {
        foreach (int i in indexes)
        {
            float off = axis(Placed[i].transform.position) - axis(basePos);
            if (Mathf.Abs(off) > LayoutTolerance)
            {
                faults.Add("#" + i + " is " + off.ToString("0.00") + " " + what);
            }
        }
    }

    /// <summary>Every placed piece must rest on something (a ray down from its underside meets a collider).</summary>
    private static void AddFloatingFaults(List<string> faults)
    {
        for (int i = 0; i < Placed.Count; i++)
        {
            Bounds box;
            if (SolidBox(Placed[i], out box) && !RestsOnSomething(box, Placed[i].transform))
            {
                faults.Add("#" + i + " floats: nothing under it within 0.25 m");
            }
        }
    }

    /// <summary>The box around all solid colliders of a piece; false when it has none.</summary>
    private static bool SolidBox(GameObject piece, out Bounds box)
    {
        box = default;
        bool any = false;
        foreach (Collider c in piece.GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger)
            {
                continue;
            }

            if (any)
            {
                box.Encapsulate(c.bounds);
            }
            else
            {
                box = c.bounds;
                any = true;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PlacedLayoutHooks.SolidBox: returns {any} (box={box})");
        }

        return any;
    }

    /// <summary>A ray down from just above the box underside meets a collider that is not part of the piece.</summary>
    private static bool RestsOnSomething(Bounds box, Transform piece)
    {
        var from = new Vector3(box.center.x, box.min.y + 0.05f, box.center.z);
        bool grounded = false;
        foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, GroundProbe))
        {
            grounded = !h.collider.transform.IsChildOf(piece);
            if (grounded)
            {
                break;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PlacedLayoutHooks.RestsOnSomething: returns {grounded} (piece={piece})");
        }

        return grounded;
    }
}
