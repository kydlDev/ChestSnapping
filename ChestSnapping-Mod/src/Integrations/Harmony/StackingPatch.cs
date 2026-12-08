// StackingPatch.cs - Lets a chest be placed on another chest. Vanilla refuses it only because the ...

using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Infrastructure;
using ChestSnapping.Features.Stacking.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Integrations.Harmony;

/// <summary>
///     Lets a chest be placed on another chest. Vanilla refuses it only because the chest you aim at has
///     WearNTear.m_supports = false (see StackingRules). Prefix: when a chest ghost is aimed at a chest, that chest's
///     m_supports is set to true for
///     this one call;
///     Finalizer: it is set back (also after an exception), so no chest ever stays a structural support and building
///     stability is untouched. Everything else vanilla checks (clipping, wards, water, ...) still runs.
/// </summary>
[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
internal static class StackingPatch
{
    private const float RayLength = 50f; // same as Player.PieceRayTest

    internal static void Prefix(GameObject ___m_placementGhost, int ___m_placeRayMask, int ___m_placeWaterRayMask,
        out State __state)
    {
        __state = null;
        Piece ghostPiece;
        Piece hitPiece;
        WearNTear wear = null;
        bool aimed = TryAim(___m_placementGhost, ___m_placeRayMask, ___m_placeWaterRayMask, out ghostPiece,
            out hitPiece);
        if (aimed)
        {
            wear = Decide(___m_placementGhost, hitPiece);
        }

        if (wear == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("StackingPatch.Prefix:50", RuleLog.StatusSeconds,
                    $"StackingPatch.Prefix: returns - inputs (___m_placementGhost={___m_placementGhost}, " +
                    $"___m_placeRayMask={___m_placeRayMask}, ___m_placeWaterRayMask={___m_placeWaterRayMask})");
            }

            return;
        }

        __state = new State { Wear = wear, Ghost = ghostPiece, GhostNotOnTilting = ghostPiece.m_notOnTiltingSurface };
        wear.m_supports = true;
        // Aiming at the SIDE of a chest (side by side / front to back) gives a ray normal that is not "up": vanilla's
        // m_notOnTiltingSurface would call that a tilted surface. The snap moves the ghost onto the ground / floor
        // anyway, so it is allowed for this call.
        ghostPiece.m_notOnTiltingSurface = false;
        ModLog.Verbose("StackingPatch: " + ChestIdentity.GetPrefabName(___m_placementGhost) + " aimed at chest "
                       + ChestIdentity.GetPrefabName(wear.gameObject) +
                       " - counted as a support, side faces allowed, for this placement test");
    }

    /// <summary>
    ///     A chest ghost is in the hand and the camera ray hits a plain piece: gives the ghost's and the hit piece (the
    ///     latter may be null for ground or rock).
    /// </summary>
    private static bool TryAim(GameObject ghost, int rayMask, int waterRayMask, out Piece ghostPiece,
        out Piece hitPiece)
    {
        ghostPiece = null;
        hitPiece = null;
        bool ready = ModSettings.StackingOn && ghost != null && GameCamera.instance != null;
        // Cheap name test first: the raycast only runs while a chest is in the hand.
        bool aimed = false;
        if (ready && ChestIdentity.IsChest(ghost))
        {
            ghostPiece = ghost.GetComponent<Piece>();
            aimed = ghostPiece != null && TryRay(ghostPiece, rayMask, waterRayMask, out hitPiece);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("StackingPatch.TryAim", RuleLog.StatusSeconds,
                $"StackingPatch.TryAim: returns {aimed} (ghost={ghost}, ready={ready}, hitPiece={hitPiece})");
        }

        return aimed;
    }

    /// <summary>
    ///     The camera ray hits a collider without a rigidbody: gives the piece it belongs to (may be null).
    /// </summary>
    private static bool TryRay(Piece ghostPiece, int rayMask, int waterRayMask, out Piece hitPiece)
    {
        // Same mask choice as Player.UpdatePlacementGhost: a piece that may not be in water uses the water ray mask.
        int mask = ghostPiece.m_waterPiece || ghostPiece.m_noInWater ? waterRayMask : rayMask;
        Transform cam = GameCamera.instance.transform;
        RaycastHit hit;
        hitPiece = null;
        bool hitSomething = Physics.Raycast(cam.position, cam.forward, out hit, RayLength, mask);
        bool usable = hitSomething && hit.collider != null && hit.collider.attachedRigidbody == null;
        if (usable)
        {
            hitPiece = hit.collider.GetComponentInParent<Piece>();
            ModLog.Verbose("StackingPatch: ray hit " + hit.collider.name + ", piece " +
                           (hitPiece == null ? "none" : hitPiece.name));
        }
        else
        {
            string why = "camera ray hit nothing (mask " + mask + ")";
            if (hitSomething)
            {
                why = "ray hit " + (hit.collider == null ? "no collider" : hit.collider.name + " (has a rigidbody)");
            }

            ModLog.Verbose("StackingPatch: " + why + " - vanilla decides");
        }

        return usable;
    }

    internal static void Finalizer(State __state)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackingPatch.Finalizer(__state={__state})");
        }

        if (__state == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"StackingPatch.Finalizer: returns - inputs (__state={__state})");
            }

            return;
        }

        __state.Wear.m_supports = false;
        if (__state.Ghost != null)
        {
            __state.Ghost.m_notOnTiltingSurface = __state.GhostNotOnTilting;
        }
    }

    /// <summary>
    ///     The WearNTear that has to count as a support for this placement test, or null (also used by the TestLab
    ///     hook).
    /// </summary>
    /// <param name="ghost">The piece being placed.</param>
    /// <param name="hitPiece">The piece aimed at (may be null: ground, rock).</param>
    /// <returns>The aimed-at chest's WearNTear, or null when nothing has to change.</returns>
    internal static WearNTear Decide(GameObject ghost, Piece hitPiece)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("State.Decide", RuleLog.StatusSeconds, $"State.Decide(ghost={ghost}, hitPiece={hitPiece})");
        }

        bool inputsKnown = ModSettings.StackingOn && ghost != null && hitPiece != null;
        WearNTear wear = inputsKnown ? hitPiece.GetComponent<WearNTear>() : null;
        bool needed = wear != null && StackingRules.NeedsSupportOverride(ChestIdentity.IsChest(ghost),
            ChestIdentity.IsChest(hitPiece.gameObject), wear.m_supports);
        WearNTear support = needed ? wear : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("State.Decide:175", RuleLog.StatusSeconds,
                $"State.Decide: returns {support} (inputsKnown={inputsKnown}, wear={wear})");
        }

        return support;
    }

    /// <summary>What Prefix changed, so Finalizer can put it back.</summary>
    internal sealed class State
    {
        internal Piece Ghost;
        internal bool GhostNotOnTilting;
        internal WearNTear Wear;
    }
}
