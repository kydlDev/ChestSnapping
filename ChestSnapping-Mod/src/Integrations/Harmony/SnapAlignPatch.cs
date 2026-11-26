using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using ChestSnapping.Core;

namespace ChestSnapping;

/// <summary>
/// A chest that snaps to another chest takes over the other chest's rotation (plus the quarter turns the player chose). Without it the ghost is a few degrees off,
/// its bounding-box corners overlap the other chest by more than the 0.2 m vanilla allows (Player.TestGhostClipping) and the ghost turns red although the two
/// only touch along an edge. Runs right after Player.FindClosestSnapPoints, before UpdatePlacementGhost moves the ghost onto the snap point, so the position
/// is computed with the corrected rotation.
/// </summary>
[HarmonyPatch(typeof(Player), "FindClosestSnapPoints")]
internal static class SnapAlignPatch
{
    private static void Postfix(bool __result, Transform ghost, Transform b)
    {
        if (!__result || !ModSettings.PrefabsOn || !ModSettings.AlignRotation.Value || ghost == null || b == null) { if (RuleLog.IsOn()) ModLog.Every("SnapAlignPatch.Postfix:19", 2d, $"SnapAlignPatch.Postfix: returns (line 19) - inputs (__result={__result}, ghost={ghost}, b={b})"); return; }
        if (!ChestSnapPoints.IsChest(ghost.gameObject)) { if (RuleLog.IsOn()) ModLog.Every("SnapAlignPatch.Postfix:20", 2d, $"SnapAlignPatch.Postfix: returns (line 20) - inputs (__result={__result}, ghost={ghost}, b={b})"); return; }

        Piece target = b.GetComponentInParent<Piece>();
        if (target == null || !ChestSnapPoints.IsChest(target.gameObject)) { if (RuleLog.IsOn()) ModLog.Every("SnapAlignPatch.Postfix:23", 2d, $"SnapAlignPatch.Postfix: returns (line 23) - inputs (__result={__result}, ghost={ghost}, b={b})"); return; }

        float before = ghost.eulerAngles.y;
        float yaw = ChestAlignment.AlignedYaw(before, target.transform.eulerAngles.y);
        if (Mathf.Abs(ChestAlignment.Delta(yaw, before)) < 0.01f) { if (RuleLog.IsOn()) ModLog.Every("SnapAlignPatch.Postfix:27", 2d, $"SnapAlignPatch.Postfix: returns (line 27) - inputs (__result={__result}, ghost={ghost}, b={b})"); return; }

        ghost.rotation = Quaternion.Euler(0f, yaw, 0f);
        ModLog.Verbose("SnapAlignPatch: " + ChestSnapPoints.GetPrefabName(ghost.gameObject) + " snapped to " + ChestSnapPoints.GetPrefabName(target.gameObject)
            + ", yaw " + before.ToString("0.0") + " -> " + yaw.ToString("0.0"));
    }
}
