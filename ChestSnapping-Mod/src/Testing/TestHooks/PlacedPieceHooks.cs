// PlacedPieceHooks.cs - TestLab hooks: place real pieces, list their layout, check overlaps, clear the area.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ChestSnapping.Features.Snapping.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Testing.TestHooks;

/// <summary>Lab hooks that put real pieces into the arena and measure them (layout, overlap, clearing).</summary>
internal static class PlacedPieceHooks
{
    internal static readonly List<GameObject> Placed = new();

    /// <summary>
    ///     Places a real piece like Player.PlacePiece (Instantiate with a ZNetView) and skips the game's 30 s support
    ///     grace (WearNTear.ShouldUpdate); keeps it in <see cref="Placed" />.
    /// </summary>
    internal static GameObject PlaceReal(GameObject source, Vector3 pos, Quaternion rot)
    {
        GameObject go = Object.Instantiate(source, pos, rot);
        WearNTear wear = go.GetComponent<WearNTear>();
        if (wear != null)
        {
            Traverse.Create(wear).Field("m_createTime").SetValue(-1f);
        }

        Placed.Add(go);
        StackPlacementHooks._stacked = go;
        return go;
    }

    /// <summary>
    ///     Counts the chests placed by the hooks: how many were placed, still exist and have building support. Example
    ///     "6 placed, 6 alive, 6 supported".
    /// </summary>
    [TestHook("chestsnapping.placedStatus")]
    internal static string PlacedStatus()
    {
        int alive = 0, supported = 0;
        foreach (GameObject go in Placed)
        {
            if (go == null)
            {
                continue;
            }

            alive++;
            WearNTear wear = go.GetComponent<WearNTear>();
            if (wear == null || Traverse.Create(wear).Method("HaveSupport").GetValue<bool>())
            {
                supported++; // no WearNTear: the support check cannot destroy it
            }
        }

        string r = Placed.Count + " placed, " + alive + " alive, " + supported + " supported";
        ModLog.Verbose("ModTestHooks: placedStatus " + r);
        return r;
    }

    /// <summary>Removes every chest placed by the hooks. Returns how many were removed.</summary>
    [TestHook("chestsnapping.placedClear")]
    internal static int PlacedClear()
    {
        int n = 0;
        foreach (GameObject go in Placed)
        {
            if (go == null)
            {
                continue;
            }

            ZNetScene.instance.Destroy(go);
            n++;
        }

        Placed.Clear();
        StackPlacementHooks._stacked = null;
        return n;
    }

    /// <summary>
    ///     Clears trees, bushes, pickables and rocks and levels the ground around the player with DrakesTestLab's own
    ///     arena builder (the lab's "Flatten here only"). Returns "started"; wait until <c>chestsnapping.areaBusy</c>
    ///     is false.
    /// </summary>
    [TestHook("chestsnapping.clearArea")]
    internal static string ClearArea(float radius)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "no player";
        }

        var builder = Type.GetType("DrakesTestLab.Bootstrap.ArenaBuilder, DrakesTestLab");
        if (builder == null)
        {
            return "DrakesTestLab ArenaBuilder not found";
        }

        MethodInfo build = builder.GetMethod("BuildAt", BindingFlags.Public | BindingFlags.Static);
        if (build == null)
        {
            return "ArenaBuilder.BuildAt not found";
        }

        var routine = (IEnumerator)build.Invoke(null,
            new object[] { player.transform.position, false, false, radius, null, 0f });
        player.StartCoroutine(routine);
        ModLog.Verbose("ModTestHooks: clearArea radius " + radius + " around " + player.transform.position);
        return "started";
    }

    /// <summary>True while the lab's arena builder is still clearing and levelling.</summary>
    [TestHook("chestsnapping.areaBusy")]
    internal static bool AreaBusy()
    {
        var builder = Type.GetType("DrakesTestLab.Bootstrap.ArenaBuilder, DrakesTestLab");
        PropertyInfo busy = builder?.GetProperty("Busy", BindingFlags.Public | BindingFlags.Static);
        return busy != null && (bool)busy.GetValue(null, null);
    }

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
            var b = default(Bounds);
            bool any = false;
            if (go != null)
            {
                foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.enabled || mr.name.IndexOf("open", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mr.name.EndsWith("LOD"))
                    {
                        continue;
                    }

                    if (!any)
                    {
                        b = mr.bounds;
                        any = true;
                    }
                    else
                    {
                        b.Encapsulate(mr.bounds);
                    }
                }
            }

            boxes.Add(b);
        }

        float worst = 0f;
        string pair = "-";
        for (int i = 0; i < boxes.Count; i++)
        {
            for (int j = i + 1; j < boxes.Count; j++)
            {
                Vector3 a = boxes[i].size, bsz = boxes[j].size;
                if (a == Vector3.zero || bsz == Vector3.zero)
                {
                    continue;
                }

                Vector3 d = boxes[i].center - boxes[j].center;
                float ox = (a.x + bsz.x) * 0.5f - Mathf.Abs(d.x);
                float oy = (a.y + bsz.y) * 0.5f - Mathf.Abs(d.y);
                float oz = (a.z + bsz.z) * 0.5f - Mathf.Abs(d.z);
                if (ox <= 0f || oy <= 0f || oz <= 0f)
                {
                    continue;
                }

                float depth = Mathf.Min(ox, Mathf.Min(oy, oz));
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

    /// <summary>
    ///     Puts every placed piece of a prefab within 25 m of the player at one common height: the highest of them plus
    ///     <paramref name="above" /> metres (test floors that must be level and clear of terrain that is still
    ///     settling). Returns "levelled N".
    /// </summary>
    [TestHook("chestsnapping.liftPieces")]
    internal static string LiftPieces(string prefab, float above)
    {
        var pieces = new List<Piece>();
        float top = float.MinValue;
        foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
        {
            if (piece.GetComponent<ZNetView>() == null || ChestIdentity.GetPrefabName(piece.gameObject) != prefab)
            {
                continue;
            }

            if (Player.m_localPlayer != null &&
                Vector3.Distance(piece.transform.position, Player.m_localPlayer.transform.position) > 25f)
            {
                continue;
            }

            pieces.Add(piece);
            top = Mathf.Max(top, piece.transform.position.y);
        }

        foreach (Piece piece in pieces)
        {
            Vector3 pos = piece.transform.position;
            pos.y = top + above;
            piece.transform.position = pos;
        }

        Physics.SyncTransforms();
        return "levelled " + pieces.Count;
    }

    /// <summary>
    ///     Every buildable container prefab of the game with the snap-point source and the measured box
    ///     (colliders+visible meshes): "name=source size". Used to see which storage pieces ChestSnapping knows.
    /// </summary>
    [TestHook("chestsnapping.containerList")]
    internal static string ContainerList()
    {
        var rows = new List<string>();
        foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
        {
            if (prefab == null || prefab.GetComponent<Piece>() == null || prefab.GetComponent<Container>() == null)
            {
                continue;
            }

            Bounds b;
            string size = ChestBounds.TryGetLocalBounds(prefab.transform, out b)
                ? b.size.ToString("0.00")
                : "no box";
            rows.Add(prefab.name + "=" + (ChestIdentity.Source(prefab) ?? "none") + " " + size +
                     (ChestIdentity.IsPlainContainer(prefab) ? "" : " [ship/cart]"));
        }

        rows.Sort(StringComparer.OrdinalIgnoreCase);
        return string.Join(" ; ", rows.ToArray());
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
        const float tol = 0.06f;
        if (Placed.Count < 8)
        {
            return "need 8 placed chests, have " + Placed.Count;
        }

        var faults = new List<string>();
        Vector3 b = Placed[0].transform.position;
        for (int i = 1; i <= 2; i++)
        {
            Vector3 d = Placed[i].transform.position - Placed[i - 1].transform.position;
            if (Mathf.Abs(d.x) > tol || Mathf.Abs(d.z) > tol || d.y < 0.1f)
            {
                faults.Add("#" + i + " is not stacked straight on #" + (i - 1) + " (offset " + d.ToString("0.00") +
                           ")");
            }
        }

        foreach (int i in new[] { 3, 4, 5, 6, 7 })
        {
            if (Mathf.Abs(Placed[i].transform.position.y - b.y) > tol)
            {
                faults.Add("#" + i + " is " + (Placed[i].transform.position.y - b.y).ToString("0.00") +
                           " m off the height of #0");
            }
        }

        foreach (int i in new[] { 3, 4 })
        {
            if (Mathf.Abs(Placed[i].transform.position.z - b.z) > tol)
            {
                faults.Add("#" + i + " is " + (Placed[i].transform.position.z - b.z).ToString("0.00") +
                           " m out of line (depth) with #0");
            }
        }

        foreach (int i in new[] { 6, 7 })
        {
            if (Mathf.Abs(Placed[i].transform.position.x - b.x) > tol)
            {
                faults.Add("#" + i + " is " + (Placed[i].transform.position.x - b.x).ToString("0.00") +
                           " m out of line (across) with #0");
            }
        }

        for (int i = 0; i < Placed.Count; i++)
        {
            var box = default(Bounds);
            bool any = false;
            foreach (Collider c in Placed[i].GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger)
                {
                    continue;
                }

                if (!any)
                {
                    box = c.bounds;
                    any = true;
                }
                else
                {
                    box.Encapsulate(c.bounds);
                }
            }

            if (!any)
            {
                continue;
            }

            var from = new Vector3(box.center.x, box.min.y + 0.05f, box.center.z);
            bool grounded = false;
            foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 0.3f))
            {
                if (!h.collider.transform.IsChildOf(Placed[i].transform))
                {
                    grounded = true;
                    break;
                }
            }

            if (!grounded)
            {
                faults.Add("#" + i + " floats: nothing under it within 0.25 m");
            }
        }

        string r = faults.Count == 0 ? "layout ok" : "layout faults: " + string.Join("; ", faults.ToArray());
        ModLog.Verbose("ModTestHooks: placedLayout " + r);
        return r;
    }

    /// <summary>
    ///     Snap points of a ghost (made like the game makes it: no ZNetView init) against a normally placed copy of the
    ///     same prefab: "ghost p3 (..) / placed p3 (..) | boxes". They must be identical, or chests snap off by the
    ///     difference.
    /// </summary>
    [TestHook("chestsnapping.pointCompare")]
    internal static string PointCompare(string prefab)
    {
        GameObject source = ModTestHooks.Prefab(prefab);
        GameObject ghost;
        ZNetView.m_forceDisableInit = true;
        try
        {
            ghost = Object.Instantiate(source, new Vector3(0f, -500f, 0f), Quaternion.identity);
        }
        finally
        {
            ZNetView.m_forceDisableInit = false;
        }

        GameObject placed = Object.Instantiate(source, new Vector3(0f, -520f, 0f), Quaternion.identity);
        string r = prefab + ":";
        foreach (int i in new[] { 0, 3, 6, 9 })
        {
            Transform g = StackPlacementHooks.FindPoint(ghost.transform, i),
                p = StackPlacementHooks.FindPoint(placed.transform, i);
            r += " p" + i + " ghost " + (g == null ? "none" : g.localPosition.ToString("0.000")) + " placed " +
                 (p == null ? "none" : p.localPosition.ToString("0.000")) + " |";
        }

        Bounds gb, pb;
        ChestBounds.TryGetLocalBounds(ghost.transform, out gb);
        ChestBounds.TryGetLocalBounds(placed.transform, out pb);
        r += " box ghost " + gb.center.ToString("0.000") + " " + gb.size.ToString("0.000") + " placed " +
             pb.center.ToString("0.000") + " " + pb.size.ToString("0.000");
        var list = new List<Transform>();
        ghost.GetComponent<Piece>().GetSnapPoints(list);
        r += " | list(" + list.Count + "):";
        for (int i = 0; i < list.Count; i++)
        {
            r += " " + i + "=" + list[i].name + list[i].localPosition.ToString("0.00");
        }

        r += " | colliders:";
        foreach (Collider c in placed.GetComponentsInChildren<Collider>(true))
        {
            r += " " + c.name + "/" + LayerMask.LayerToName(c.gameObject.layer) + (c.enabled ? "" : "(off)") +
                 (c.isTrigger ? "(trig)" : "");
        }

        r += " | root layer " + LayerMask.LayerToName(placed.layer);
        r += " | scale " + ghost.transform.localScale.ToString("0.000");
        Object.Destroy(ghost);
        Object.Destroy(placed);
        return r;
    }
}
