// StackPlacementHooks.cs - TestLab hooks: stack a chest on a chest, snap a ghost onto a point.

using System;
using System.Collections.Generic;
using System.Text;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Testing.TestHooks;

/// <summary>Lab hooks that place chests on chests and snap ghosts (stacking and snap placement).</summary>
internal static class StackPlacementHooks
{
    private const float MinOutward = 0.0001f; // squared length below which the chest is straight below the player
    private const float AimInset = 0.12f;
    private const float SearchRadius = 10f;
    private const float NeighbourRadius = 6f;
    private const float SamePointDistance = 0.03f;
    private const int NearestPoints = 3;
    private const float AimDistance = 1.5f; // how far outside the chest the camera stands
    private const float AimHeight = 1.2f;
    private const float BottomCornerBand = 0.3f; // a point this close to the chest's base is a bottom point
    private const float BottomLift = 0.15f;

    internal static GameObject Stacked { get; set; }

    /// <summary>
    ///     Places a REAL chest of prefab <paramref name="prefab" /> on top of the <paramref name="index" />-th nearest
    ///     placed chest <paramref name="onPrefab" /> (0 = nearest), the way Player.PlacePiece does (Instantiate with a
    ///     ZNetView), so the game's building support runs on it. Returns "placed" or the reason it was not.
    /// </summary>
    [TestHook("chestsnapping.stackNew")]
    internal static string StackNew(string prefab, string onPrefab, int index, int onIndex = -1)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            throw new HookFailure("no local player");
        }

        Piece lower;
        string problem = FindLower(player, onPrefab, index, onIndex, out lower);
        Bounds lowerBounds = default;
        Bounds newBounds = default;
        GameObject source = null;
        if (problem == null && !ChestBounds.TryGetLocalBounds(lower.transform, out lowerBounds))
        {
            problem = "no bounds on the lower chest";
        }

        if (problem == null)
        {
            source = ModTestHooks.Prefab(prefab);
            problem = ChestBounds.TryGetLocalBounds(source.transform, out newBounds) ? null : "no bounds on " + prefab;
        }

        if (problem == null)
        {
            Vector3 top = lower.transform.TransformPoint(
                new Vector3(lowerBounds.center.x, lowerBounds.max.y, lowerBounds.center.z));
            Vector3 pos = top + Vector3.up * -newBounds.min.y;
            pos.x = top.x;
            pos.z = top.z;
            PlacedPieceHooks.PlaceReal(source, pos,
                ChestIdentity.IsChest(lower.gameObject) ? lower.transform.rotation : Quaternion.identity);
            ModLog.Verbose("ModTestHooks: stackNew " + prefab + " on " + onPrefab + " #" + index + " at " + pos);
        }

        return problem ?? "placed";
    }

    /// <summary>
    ///     The chest to stack on (the lab's #onIndex, or the index-th nearest of the prefab); else the reason.
    /// </summary>
    private static string FindLower(Player player, string onPrefab, int index, int onIndex, out Piece lower)
    {
        lower = null;
        string problem = null;
        if (onIndex >= 0)
        {
            lower = PlacedPiece(onIndex);
            problem = lower == null
                ? "placed chest #" + onIndex + " does not exist (placed " + PlacedPieceHooks.Placed.Count + ")"
                : null;
        }
        else
        {
            List<Piece> lowers = PiecesOf(onPrefab);
            Vector3 here = player.transform.position;
            lowers.Sort((a, b) => Vector3.Distance(a.transform.position, here)
                .CompareTo(Vector3.Distance(b.transform.position, here)));
            bool inRange = index >= 0 && index < lowers.Count;
            lower = inRange ? lowers[index] : null;
            problem = inRange
                ? null
                : "no placed " + onPrefab + " with index " + index + " (found " + lowers.Count + ")";
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackPlacementHooks.FindLower: returns {problem ?? "ok"} (lower={lower})");
        }

        return problem;
    }

    /// <summary>The Piece of the lab's placed chest #index, or null.</summary>
    private static Piece PlacedPiece(int index)
    {
        bool exists = index >= 0 && index < PlacedPieceHooks.Placed.Count && PlacedPieceHooks.Placed[index] != null;
        Piece piece = exists ? PlacedPieceHooks.Placed[index].GetComponent<Piece>() : null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackPlacementHooks.PlacedPiece: returns {piece} (index={index})");
        }

        return piece;
    }

    /// <summary>Every real (networked) piece of the prefab in the world.</summary>
    private static List<Piece> PiecesOf(string prefab)
    {
        var pieces = new List<Piece>();
        foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
        {
            if (piece.GetComponent<ZNetView>() != null && ChestIdentity.GetPrefabName(piece.gameObject) == prefab)
            {
                pieces.Add(piece);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackPlacementHooks.PiecesOf: returns {pieces.Count} piece(s) of {prefab}");
        }

        return pieces;
    }

    /// <summary>The piece nearest to <paramref name="from" />, or null for an empty list.</summary>
    private static Piece Nearest(List<Piece> pieces, Vector3 from)
    {
        Piece nearest = null;
        float best = float.MaxValue;
        foreach (Piece piece in pieces)
        {
            float d = Vector3.Distance(piece.transform.position, from);
            if (d < best)
            {
                nearest = piece;
                best = d;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackPlacementHooks.Nearest: returns {nearest} of {pieces.Count}");
        }

        return nearest;
    }

    /// <summary>Does the chest placed by stackNew still exist (the game destroys a piece without support)?</summary>
    [TestHook("chestsnapping.stackedExists")]
    internal static bool StackedExists()
    {
        return Stacked != null;
    }

    /// <summary>Does the stacked chest have building support (WearNTear.HaveSupport)? False when it is gone.</summary>
    [TestHook("chestsnapping.stackedSupported")]
    internal static bool StackedSupported()
    {
        WearNTear wear = Stacked != null ? Stacked.GetComponent<WearNTear>() : null;
        return wear != null && Traverse.Create(wear).Method("HaveSupport").GetValue<bool>();
    }

    internal static Transform FindPoint(Transform root, int index)
    {
        string name = SnapLayout.Points[index].ObjectName;
        Transform found = null;
        for (int i = 0; found == null && i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            found = child.name == name ? child : null;
        }

        return found;
    }

    /// <summary>
    ///     The vanilla placement pipeline with a forced snap point, the way a player does it: the camera is pointed at
    ///     snap point <paramref name="targetPoint" /> of the nearest placed <paramref name="onPrefab" />, the ghost of
    ///     <paramref name="prefab" /> gets snap point <paramref name="ghostPoint" /> selected (Q / E) (rotation = the
    ///     player's rotate steps of 22.5 degrees) and Player.UpdatePlacementGhost runs (with every patch). Returns
    ///     "status=.. gap=metres clip=metres pairs=..": the placement status, how far the two snap points ended up from
    ///     each other, and the deepest overlap the game's clipping rule sees (with what).
    /// </summary>
    [TestHook("chestsnapping.snapPlacement")]
    internal static string SnapPlacement(string prefab, string onPrefab, int ghostPoint, int targetPoint, int rotation,
        int onIndex = -1, bool place = false)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            throw new HookFailure("no local player");
        }

        if (GameCamera.instance == null)
        {
            throw new HookFailure("no GameCamera");
        }

        Piece target;
        Transform targetPointTransform;
        string problem = FindTarget(player, onPrefab, onIndex, targetPoint, out target, out targetPointTransform);
        if (problem != null)
        {
            return problem;
        }

        Vector3 aimAt;
        Vector3 from = AimFrom(player, target, targetPointTransform.position, out aimAt);
        GameObject ghost = MakeGhost(prefab);
        string r;
        using (var sandbox = new PlacementSandbox(player, ghost, from, aimAt, ghostPoint, rotation))
        {
            string status = sandbox.UpdateGhost();
            r = Report(ghost, ghostPoint, target, targetPointTransform, status, from, aimAt);
            if (place && status == "Valid")
            {
                PlacedPieceHooks.PlaceReal(ModTestHooks.Prefab(prefab), ghost.transform.position,
                    ghost.transform.rotation);
                r += " | PLACED as #" + (PlacedPieceHooks.Placed.Count - 1);
            }
        }

        ModLog.Verbose("ModTestHooks: snapPlacement " + prefab + "#" + ghostPoint + " on " + onPrefab + "#" +
                       targetPoint + " -> " + r);
        return r;
    }

    /// <summary>The chest to snap onto and its snap point; else the reason there is none.</summary>
    private static string FindTarget(Player player, string onPrefab, int onIndex, int targetPoint, out Piece target,
        out Transform pointTransform)
    {
        target = onIndex >= 0 ? PlacedPiece(onIndex) : Nearest(PiecesOf(onPrefab), player.transform.position);
        pointTransform = target != null ? FindPoint(target.transform, targetPoint) : null;
        string problem = null;
        if (target == null)
        {
            problem = "no placed " + onPrefab + (onIndex >= 0 ? " #" + onIndex : "");
        }
        else if (pointTransform == null)
        {
            problem = "target has no snap point " + targetPoint;
        }
        else
        {
            // the target and its snap point exist
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackPlacementHooks.FindTarget: returns {problem ?? "ok"} (target={target})");
        }

        return problem;
    }

    /// <summary>
    ///     Where the camera stands (outside the chest, so the ray never crosses the chest first) and the point it looks
    ///     at (a little inside the chest, so the ray lands on the chest and not on the floor next to a bottom corner).
    /// </summary>
    private static Vector3 AimFrom(Player player, Piece target, Vector3 pointPosition, out Vector3 aimAt)
    {
        Vector3 outward = pointPosition - target.transform.position;
        outward.y = 0f;
        if (outward.sqrMagnitude < MinOutward)
        {
            outward = player.transform.position - pointPosition;
        }

        Vector3 from = pointPosition + outward.normalized * AimDistance + Vector3.up * AimHeight;
        bool bottomPoint = pointPosition.y < target.transform.position.y + BottomCornerBand;
        Vector3 lift = bottomPoint ? Vector3.up * BottomLift : Vector3.zero;
        aimAt = pointPosition + -outward.normalized * AimInset + lift;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackPlacementHooks.AimFrom: returns {from}, aimAt {aimAt}");
        }

        return from;
    }

    /// <summary>A ghost made like the game makes it (no ZNetView init), on the ghost layer.</summary>
    private static GameObject MakeGhost(string prefab)
    {
        GameObject ghost;
        ZNetView.m_forceDisableInit = true;
        try
        {
            ghost = Object.Instantiate(ModTestHooks.Prefab(prefab));
        }
        finally
        {
            ZNetView.m_forceDisableInit = false;
        }

        int ghostLayer = LayerMask.NameToLayer("ghost");
        foreach (Transform tr in ghost.GetComponentsInChildren<Transform>(true))
        {
            tr.gameObject.layer = ghostLayer;
        }

        return ghost;
    }

    /// <summary>The one-line result of a placement test (see <see cref="SnapPlacement" />).</summary>
    private static string Report(GameObject ghost, int ghostPoint, Piece target, Transform targetPointTransform,
        string status, Vector3 from, Vector3 aimAt)
    {
        Transform ghostPointTransform = FindPoint(ghost.transform, ghostPoint);
        float gap = ghostPointTransform == null
            ? -1f
            : Vector3.Distance(ghostPointTransform.position, targetPointTransform.position);
        float worst;
        string pairs = PenetrationReport(ghost, out worst);
        string snappedTo = ghostPointTransform == null ? "" : SnappedToReport(ghost, ghostPointTransform);
        string near = ghostPointTransform == null ? "" : NearestReport(ghost, ghostPointTransform);
        string r = "nearest=" + near + " snappedTo=" + snappedTo + " status=" + status + " gap=" +
                   gap.ToString("0.000") + " clip=" + worst.ToString("0.000") + " pairs=" + pairs
                   + " | cam " + from.ToString("0.00") + " aim " + aimAt.ToString("0.00") + " | ghost pos " +
                   ghost.transform.position.ToString("0.000") + " yaw " +
                   ghost.transform.eulerAngles.y.ToString("0.0")
                   + " point " +
                   (ghostPointTransform == null ? "-" : ghostPointTransform.position.ToString("0.000"))
                   + " | target pos " + target.transform.position.ToString("0.000") + " yaw " +
                   target.transform.eulerAngles.y.ToString("0.0")
                   + " point " + targetPointTransform.position.ToString("0.000");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StackPlacementHooks.Report: returns {r}");
        }

        return r;
    }

    /// <summary>"mine x other@piece d=..; " for every collider of the ghost that penetrates something.</summary>
    private static string PenetrationReport(GameObject ghost, out float worst)
    {
        int mask = Traverse.Create(Player.m_localPlayer).Field("m_placeRayMask").GetValue<int>();
        worst = 0f;
        var pairs = new StringBuilder();
        foreach (Collider mine in ghost.GetComponentsInChildren<Collider>())
        {
            foreach (Collider other in Physics.OverlapSphere(ghost.transform.position, SearchRadius, mask))
            {
                Vector3 dir;
                float distance;
                bool inside = Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation, other,
                    other.transform.position, other.transform.rotation, out dir, out distance);
                if (inside)
                {
                    worst = Mathf.Max(worst, distance);
                    Piece owner = other.GetComponentInParent<Piece>();
                    pairs.Append(mine.name).Append(" x ").Append(other.name).Append("@")
                        .Append(owner != null ? owner.name : "-").Append(" d=").Append(distance.ToString("0.000"))
                        .Append("; ");
                }
            }
        }

        return pairs.ToString();
    }

    /// <summary>The snap points of other pieces that sit on the ghost's selected snap point.</summary>
    private static string SnappedToReport(GameObject ghost, Transform ghostPointTransform)
    {
        var snappedTo = new StringBuilder();
        var pts = new List<Transform>();
        foreach (Piece other in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
        {
            bool neighbour = other.gameObject != ghost &&
                             Vector3.Distance(other.transform.position, ghost.transform.position) <= NeighbourRadius;
            if (!neighbour)
            {
                continue;
            }

            pts.Clear();
            other.GetSnapPoints(pts);
            for (int i = 0; i < pts.Count; i++)
            {
                if (Vector3.Distance(pts[i].position, ghostPointTransform.position) < SamePointDistance)
                {
                    snappedTo.Append(other.name).Append("[").Append(i).Append("]y=")
                        .Append(pts[i].position.y.ToString("0.000")).Append(" ");
                }
            }
        }

        return snappedTo.ToString();
    }

    /// <summary>The three snap points of the world that are nearest to the ghost's selected snap point.</summary>
    private static string NearestReport(GameObject ghost, Transform ghostPointTransform)
    {
        var near = new StringBuilder();
        var all = new List<Transform>();
        var ps = new List<Piece>();
        Piece.GetSnapPoints(ghost.transform.position, SearchRadius, all, ps);
        all.Sort((x, y) => Vector3.Distance(x.position, ghostPointTransform.position)
            .CompareTo(Vector3.Distance(y.position, ghostPointTransform.position)));
        for (int i = 0; i < Mathf.Min(NearestPoints, all.Count); i++)
        {
            near.Append(all[i].GetComponentInParent<Piece>().name).Append(":").Append(all[i].name)
                .Append(all[i].position.ToString("0.000")).Append(" d=")
                .Append(Vector3.Distance(all[i].position, ghostPointTransform.position).ToString("0.000"))
                .Append(" ; ");
        }

        return near.ToString();
    }

    /// <summary>
    ///     Puts the camera and the player's placement fields where a placement test needs them and puts everything back
    ///     (and destroys the ghost) when disposed.
    /// </summary>
    private sealed class PlacementSandbox : IDisposable
    {
        private readonly Transform _cam;
        private readonly Vector3 _camPos;
        private readonly Quaternion _camRot;
        private readonly GameObject _ghost;
        private readonly Traverse _player;
        private readonly GameObject _previous;
        private readonly int _previousRotation;
        private readonly int _previousSnap;

        internal PlacementSandbox(Player player, GameObject ghost, Vector3 from, Vector3 aimAt, int ghostPoint,
            int rotation)
        {
            _ghost = ghost;
            _player = Traverse.Create(player);
            _cam = GameCamera.instance.transform;
            _camPos = _cam.position;
            _camRot = _cam.rotation;
            _previous = _player.Field("m_placementGhost").GetValue<GameObject>();
            _previousSnap = _player.Field("m_manualSnapPoint").GetValue<int>();
            _previousRotation = _player.Field("m_placeRotation").GetValue<int>();
            _cam.position = from;
            _cam.rotation = Quaternion.LookRotation(aimAt - from);
            _player.Field("m_placementGhost").SetValue(ghost);
            _player.Field("m_manualSnapPoint").SetValue(ghostPoint);
            _player.Field("m_placeRotation").SetValue(rotation);
        }

        public void Dispose()
        {
            _cam.position = _camPos;
            _cam.rotation = _camRot;
            _player.Field("m_placementGhost").SetValue(_previous);
            _player.Field("m_manualSnapPoint").SetValue(_previousSnap);
            _player.Field("m_placeRotation").SetValue(_previousRotation);
            GameObject marker = _player.Field("m_placementMarkerInstance").GetValue<GameObject>();
            if (marker != null)
            {
                marker.SetActive(false);
            }

            Object.Destroy(_ghost);
        }

        /// <summary>Runs Player.UpdatePlacementGhost (with every patch) and gives the placement status.</summary>
        internal string UpdateGhost()
        {
            _player.Method("UpdatePlacementGhost", new[] { typeof(bool) }, new object[] { false }).GetValue();
            Physics.SyncTransforms();
            string status = _player.Field("m_placementStatus").GetValue().ToString();
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"StackPlacementHooks.UpdateGhost: returns {status}");
            }

            return status;
        }
    }
}
