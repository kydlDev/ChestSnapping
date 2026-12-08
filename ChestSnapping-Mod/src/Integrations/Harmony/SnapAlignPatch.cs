// SnapAlignPatch.cs - A chest that snaps to another chest takes over the other chest's rotation (plus ...

using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Domain;
using ChestSnapping.Features.Snapping.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Integrations.Harmony;

/// <summary>
///     A chest that snaps to another chest takes over the other chest's rotation (plus the quarter turns the player
///     chose). Without it the ghost is a few degrees off, its bounding-box corners overlap the other chest by more than
///     the 0.2 m vanilla allows (Player.TestGhostClipping) and the ghost turns red although the two only touch along an
///     edge. Runs right after Player.FindClosestSnapPoints, before UpdatePlacementGhost moves the ghost onto the snap
///     point, so the position is computed with the corrected rotation.
/// </summary>
[HarmonyPatch(typeof(Player), "FindClosestSnapPoints")]
internal static class SnapAlignPatch
{
    private const float TurnTolerance = 0.01f; // degrees that still count as no turn

    internal static void Postfix(bool __result, Transform ghost, Transform b)
    {
        Piece target;
        if (!Eligible(__result, ghost, b) || !TryFindTarget(ghost, b, out target))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapAlignPatch.Postfix:28", RuleLog.StatusSeconds,
                    $"SnapAlignPatch.Postfix: returns - inputs (__result={__result}, ghost={ghost}, " +
                    $"b={b})");
            }

            return;
        }

        float before = ghost.eulerAngles.y;
        float yaw = ChestAlignment.AlignedYaw(before, target.transform.eulerAngles.y);
        if (Mathf.Abs(ChestAlignment.Delta(yaw, before)) < TurnTolerance)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SnapAlignPatch.Postfix:64", RuleLog.StatusSeconds,
                    $"SnapAlignPatch.Postfix: returns - inputs (__result={__result}, ghost={ghost}, " +
                    $"b={b})");
            }

            return;
        }

        ghost.rotation = Quaternion.Euler(0f, yaw, 0f);
        ModLog.Verbose("SnapAlignPatch: " + ChestIdentity.GetPrefabName(ghost.gameObject) + " snapped to " +
                       ChestIdentity.GetPrefabName(target.gameObject)
                       + ", yaw " + before.ToString("0.0") + " -> " + yaw.ToString("0.0"));
    }

    /// <summary>The snap found a point, the feature is on and both transforms exist.</summary>
    private static bool Eligible(bool snapped, Transform ghost, Transform b)
    {
        bool featureOn = ModSettings.PrefabsOn && ModSettings.AlignRotation.Value;
        bool transformsKnown = ghost != null && b != null;
        bool eligible = snapped && featureOn && transformsKnown;
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAlignPatch.Eligible", RuleLog.StatusSeconds,
                $"SnapAlignPatch.Eligible: returns {eligible} (snapped={snapped}, featureOn={featureOn}, " +
                $"transformsKnown={transformsKnown})");
        }

        return eligible;
    }

    /// <summary>The ghost and the piece it snaps to are both chests: gives that piece.</summary>
    private static bool TryFindTarget(Transform ghost, Transform b, out Piece target)
    {
        bool ghostIsChest = ChestIdentity.IsChest(ghost.gameObject);
        target = ghostIsChest ? b.GetComponentInParent<Piece>() : null;
        bool found = target != null && ChestIdentity.IsChest(target.gameObject);
        if (RuleLog.IsOn())
        {
            ModLog.Every("SnapAlignPatch.TryFindTarget", RuleLog.StatusSeconds,
                $"SnapAlignPatch.TryFindTarget: returns {found} (ghost={ghost}, ghostIsChest={ghostIsChest}, " +
                $"target={target})");
        }

        return found;
    }
}
