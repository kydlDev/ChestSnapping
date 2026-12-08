// ModTestHooks.cs - KydlCore D-084: hooks for DrakesTestLab (tests/TestLab/suites/ChestSnapping). They ...

using System;
using ChestSnapping.Bootstrap;
using ChestSnapping.Features.Adjustments.Domain;
using ChestSnapping.Features.Adjustments.Infrastructure;
using ChestSnapping.Features.Snapping.Infrastructure;
using ChestSnapping.Integrations.Harmony;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Testing.TestHooks;

/// <summary>
///     KydlCore D-084: hooks for DrakesTestLab (tests/TestLab/suites/ChestSnapping). They read the real prefabs of the
///     loaded world.
/// </summary>
internal static class ModTestHooks
{
    private const int HeightDecimals = 3;

    internal static GameObject Prefab(string name)
    {
        GameObject p = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
        if (p == null)
        {
            throw new HookFailure("prefab " + name + " not found (no world loaded?)");
        }

        return p;
    }

    /// <summary>
    ///     Every test starts here (MIGRATION_PLAN C26): the player on the open arena spot 70 m from the lab start,
    ///     facing +z, god mode on.
    /// </summary>
    [TestHook("chestsnapping.arena")]
    internal static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// <summary>
    ///     Is the feature running (FeatureRegistry state after its Enable switches)? ids: snapping, adjustments.
    /// </summary>
    [TestHook("chestsnapping.featureRunning")]
    internal static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }

    /// <summary>Is this tab (settings) registered in the KY hub right now?</summary>
    [TestHook("chestsnapping.tabRegistered")]
    internal static bool TabRegistered(string id)
    {
        return KyHub.HasTab(Plugin.ModGuid, id);
    }

    [TestHook("chestsnapping.selftest")]
    internal static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// <summary>
    ///     "default", "extra", "api", "auto" or "none": does this prefab get snap points under the current config?
    /// </summary>
    [TestHook("chestsnapping.source")]
    internal static string Source(string prefab)
    {
        return ChestIdentity.Source(Prefab(prefab)) ?? "none";
    }

    /// <summary>
    ///     Builds a placement ghost of the prefab (what the player holds while building; Piece.Awake runs) and counts
    ///     its snap points. The ghost is destroyed again; nothing is placed in the world.
    /// </summary>
    [TestHook("chestsnapping.ghostPoints")]
    internal static int GhostPoints(string prefab)
    {
        GameObject source = Prefab(prefab);
        GameObject ghost;
        ZNetView.m_forceDisableInit = true;
        try
        {
            ghost = Object.Instantiate(source);
        }
        finally
        {
            ZNetView.m_forceDisableInit = false;
        }

        try
        {
            return ChestSnapPoints.CountPoints(ghost.transform);
        }
        finally
        {
            Object.Destroy(ghost);
        }
    }

    /// <summary>
    ///     How far the saved adjustment moves the first snap point on Y (metres, rounded to 3 decimals): applied
    ///     position minus the plain measured one. 0 when there is no adjustment or [Offsets] Enable is off.
    /// </summary>
    [TestHook("chestsnapping.adjustDeltaY")]
    internal static float AdjustDeltaY(string prefab)
    {
        GameObject p = Prefab(prefab);
        Bounds bounds;
        if (!ChestBounds.TryGetLocalBounds(p.transform, out bounds))
        {
            throw new HookFailure("no bounds on " + prefab);
        }

        Vector3[] plain = ChestBounds.ComputePositions(bounds, null);
        Vector3[] applied = ChestBounds.ComputePositions(bounds, SnapAdjustments.Active(prefab));
        return (float)Math.Round(applied[0].y - plain[0].y, HeightDecimals);
    }

    /// <summary>Adds a prefab to the adjusted list, like the F6 tab's Add button. Expected outcome: true.</summary>
    [TestHook("chestsnapping.adjustAdd")]
    internal static bool AdjustAdd(string prefab)
    {
        return SnapAdjustments.Add(prefab);
    }

    /// <summary>
    ///     Removes a prefab from the adjusted list, like the F6 tab's Remove button. Expected outcome: true when it was
    ///     listed.
    /// </summary>
    [TestHook("chestsnapping.adjustRemove")]
    internal static bool AdjustRemove(string prefab)
    {
        return SnapAdjustments.Remove(prefab);
    }

    /// <summary>The adjusted prefabs, joined with ", " (what the F6 tab shows, one block each).</summary>
    [TestHook("chestsnapping.adjustedList")]
    internal static string AdjustedList()
    {
        return AdjustmentKeys.JoinList(SnapAdjustments.Names());
    }

    /// <summary>
    ///     How many config entries the section "Offsets - prefab" has right now. Expected outcome: 49 for a listed
    ///     prefab (Visible Bounds 1, Shift 3, Grow 3, 14 points x 3), 0 otherwise.
    /// </summary>
    [TestHook("chestsnapping.adjustEntries")]
    internal static int AdjustEntries(string prefab)
    {
        return SnapAdjustments.EntryCount(prefab);
    }

    /// <summary>
    ///     Does the prefab's snap box include its visible meshes under the current settings (Global Visible Bounds,
    ///     VisibleBounds, the prefab's own entry)?
    /// </summary>
    [TestHook("chestsnapping.visibleBoundsOn")]
    internal static bool VisibleBoundsOn(string prefab)
    {
        return SnapAdjustments.VisibleBoundsOn(prefab);
    }

    /// <summary>Sets the prefab's own Visible Bounds entry (the checkbox in its F6 block).</summary>
    [TestHook("chestsnapping.adjustSetVisible")]
    internal static bool AdjustSetVisible(string prefab, bool on)
    {
        return SnapAdjustments.SetVisibleBounds(prefab, on);
    }

    /// <summary>
    ///     What the measured snap box of the prefab follows right now: "visible" (it is the same as with the visible
    ///     meshes forced on and differs from colliders only), "colliders", or "same" when the prefab has no visible
    ///     mesh outside its colliders (then both are equal).
    /// </summary>
    [TestHook("chestsnapping.boundsFollow")]
    internal static string BoundsFollow(string prefab)
    {
        Transform t = Prefab(prefab).transform;
        Bounds now, on, off;
        if (!ChestBounds.TryGetLocalBounds(t, out now) || !ChestBounds.TryGetLocalBounds(t, out on, true) ||
            !ChestBounds.TryGetLocalBounds(t, out off, false))
        {
            throw new HookFailure("no bounds on " + prefab);
        }

        bool sameAsOn = (now.size - on.size).sqrMagnitude < 1e-6f;
        bool sameAsOff = (now.size - off.size).sqrMagnitude < 1e-6f;
        string r = "other";
        if (sameAsOn && sameAsOff)
        {
            r = "same";
        }
        else if (sameAsOn)
        {
            r = "visible";
        }
        else if (sameAsOff)
        {
            r = "colliders";
        }
        else
        {
            // neither matches: the result stays 'other'
        }

        ModLog.Verbose("ModTestHooks: boundsFollow " + prefab + " -> " + r + " (now " + now.size.ToString("0.000") +
                       ", visible " + on.size.ToString("0.000") + ", colliders " + off.size.ToString("0.000") + ")");
        return r;
    }

    /// <summary>
    ///     Does the spawned chest carry the extra body box that covers its visible meshes (added when they stick out of
    ///     its colliders)?
    /// </summary>
    [TestHook("chestsnapping.hasVisibleBox")]
    internal static bool HasVisibleBox(GameObject chest)
    {
        Transform box = chest.transform.Find("ChestSnapVisibleBox");
        return box != null && box.gameObject.activeSelf;
    }

    /// <summary>
    ///     Sets the shift on Y of a prefab through the same call the console commands use (SnapAdjustments.Edit), which
    ///     writes the config entries.
    /// </summary>
    [TestHook("chestsnapping.adjustSetShiftY")]
    internal static bool AdjustSetShiftY(string prefab, float y)
    {
        SnapAdjustments.Edit(prefab, a => a.Shift = new Vector3(a.Shift.x, y, a.Shift.z));
        return SnapAdjustments.Get(prefab) != null || y == 0f;
    }

    /// <summary>
    ///     "override" when StackingPatch would count the aimed-at piece as a support for a placement test of the ghost
    ///     piece (chest on chest), else "none". Uses the real prefabs and the real decision code; nothing is placed.
    /// </summary>
    [TestHook("chestsnapping.stackDecision")]
    internal static string StackDecision(string ghost, string hit)
    {
        WearNTear wear = StackingPatch.Decide(Prefab(ghost), Prefab(hit).GetComponent<Piece>());
        string r = wear != null ? "override" : "none";
        ModLog.Verbose("ModTestHooks: stackDecision " + ghost + " on " + hit + " -> " + r);
        return r;
    }

    /// <summary>WearNTear.m_supports of the prefab (a chest must never stay a support after the patch ran).</summary>
    [TestHook("chestsnapping.supports")]
    internal static bool Supports(string prefab)
    {
        WearNTear wear = Prefab(prefab).GetComponent<WearNTear>();
        if (wear == null)
        {
            throw new HookFailure("no WearNTear on " + prefab);
        }

        return wear.m_supports;
    }

    /// <summary>
    ///     Calls the public API like another mod would: ChestSnappingApi.RegisterChest. Returns the API's answer.
    /// </summary>
    [TestHook("chestsnapping.apiRegister")]
    internal static bool ApiRegister(string prefab)
    {
        return ChestSnappingApi.RegisterChest(prefab);
    }

    /// <summary>Calls ChestSnappingApi.UnregisterChest.</summary>
    [TestHook("chestsnapping.apiUnregister")]
    internal static bool ApiUnregister(string prefab)
    {
        return ChestSnappingApi.UnregisterChest(prefab);
    }

    /// <summary>
    ///     The REAL placement test: puts a ghost of the prefab into the local player's hands, runs the game's own
    ///     Player.UpdatePlacementGhost at wherever the camera looks (so StackingPatch runs for real) and returns the
    ///     resulting Player.PlacementStatus ("Valid", "Invalid", ...). The camera is pointed at the top of the nearest
    ///     placed piece of prefab <paramref name="aim" /> for this one call
    ///     (the game puts it back next frame);
    ///     the player's own ghost and the placement marker are put back; nothing is placed.
    /// </summary>
    [TestHook("chestsnapping.placementStatus")]
    internal static string PlacementStatus(string prefab, string aim)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            throw new HookFailure("no local player (no world loaded?)");
        }

        GameObject source = Prefab(prefab);
        GameObject ghost;
        ZNetView.m_forceDisableInit = true;
        try
        {
            ghost = Object.Instantiate(source);
        }
        finally
        {
            ZNetView.m_forceDisableInit = false;
        }

        Transform cam = AimCameraAtPiece(player, aim);
        Vector3 camPos = cam.position;
        Quaternion camRot = cam.rotation;

        int ghostLayer = LayerMask.NameToLayer("ghost");
        foreach (Transform t in ghost.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = ghostLayer;
        }

        var player_ = Traverse.Create(player);
        GameObject previous = player_.Field("m_placementGhost").GetValue<GameObject>();
        try
        {
            player_.Field("m_placementGhost").SetValue(ghost);
            player_.Method("UpdatePlacementGhost", new[] { typeof(bool) }, new object[] { false }).GetValue();
            string status = player_.Field("m_placementStatus").GetValue().ToString();
            ModLog.Verbose("ModTestHooks: placementStatus " + prefab + " -> " + status);
            return status;
        }
        finally
        {
            cam.position = camPos;
            cam.rotation = camRot;
            player_.Field("m_placementGhost").SetValue(previous);
            GameObject marker = player_.Field("m_placementMarkerInstance").GetValue<GameObject>();
            if (marker != null)
            {
                marker.SetActive(false);
            }

            Object.Destroy(ghost);
        }
    }

    /// <summary>
    ///     Moves the game camera 1.5 m in front of and 1.2 m above the top of the nearest placed piece named
    ///     <paramref name="aim" /> and looks at that top.
    /// </summary>
    internal static Transform AimCameraAtPiece(Player player, string aim)
    {
        if (GameCamera.instance == null)
        {
            throw new HookFailure("no GameCamera");
        }

        Piece best = null;
        float bestDistance = float.MaxValue;
        foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
        {
            if (piece.GetComponent<ZNetView>() == null || ChestIdentity.GetPrefabName(piece.gameObject) != aim)
            {
                continue;
            }

            float d = Vector3.Distance(piece.transform.position, player.transform.position);
            if (d < bestDistance)
            {
                best = piece;
                bestDistance = d;
            }
        }

        if (best == null)
        {
            throw new HookFailure("no placed piece " + aim + " near the " + nameof(player));
        }

        Bounds bounds;
        if (!ChestBounds.TryGetLocalBounds(best.transform, out bounds))
        {
            throw new HookFailure("no bounds on " + aim);
        }

        Vector3 top = best.transform.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        Vector3 toPlayer = player.transform.position - top;
        toPlayer.y = 0f;
        Vector3 from = top + toPlayer.normalized * 1.5f + Vector3.up * 1.2f;

        Transform cam = GameCamera.instance.transform;
        cam.position = from;
        cam.rotation = Quaternion.LookRotation(top - from);
        ModLog.Verbose("ModTestHooks: camera aimed at the top of " + aim + " at " + top + " from " + from);
        return cam;
    }
}
