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
    private const float ClearDistance = 25f; // pieces farther from the player than this are left alone
    private const float ParkingHeight = -500f; // where a ghost waits out of sight
    private static readonly int[] SampledPoints = { 0, 3, 6, 9 };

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
        StackPlacementHooks.Stacked = go;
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
        StackPlacementHooks.Stacked = null;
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
                Vector3.Distance(piece.transform.position, Player.m_localPlayer.transform.position) > ClearDistance)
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
            ghost = Object.Instantiate(source, new Vector3(0f, ParkingHeight, 0f), Quaternion.identity);
        }
        finally
        {
            ZNetView.m_forceDisableInit = false;
        }

        GameObject placed = Object.Instantiate(source, new Vector3(0f, -520f, 0f), Quaternion.identity);
        string r = prefab + ":";
        foreach (int i in SampledPoints)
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
