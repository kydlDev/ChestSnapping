// StackPlacementHooks.cs - TestLab hooks: stack a chest on a chest, snap a ghost onto a point.

using System.Collections.Generic;
using System.Text;
using ChestSnapping.Features.Snapping.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Testing.TestHooks;

/// <summary>Lab hooks that place chests on chests and snap ghosts (stacking and snap placement).</summary>
internal static class StackPlacementHooks
{
    internal static GameObject _stacked;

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
        if (onIndex >= 0)
        {
            if (onIndex >= PlacedPieceHooks.Placed.Count || PlacedPieceHooks.Placed[onIndex] == null)
            {
                return "placed chest #" + onIndex + " does not exist (placed " + PlacedPieceHooks.Placed.Count + ")";
            }

            lower = PlacedPieceHooks.Placed[onIndex].GetComponent<Piece>();
        }
        else
        {
            var lowers = new List<Piece>();
            foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
            {
                if (piece.GetComponent<ZNetView>() != null &&
                    ChestIdentity.GetPrefabName(piece.gameObject) == onPrefab)
                {
                    lowers.Add(piece);
                }
            }

            lowers.Sort((a, b) => Vector3.Distance(a.transform.position, player.transform.position)
                .CompareTo(Vector3.Distance(b.transform.position, player.transform.position)));
            if (index < 0 || index >= lowers.Count)
            {
                return "no placed " + onPrefab + " with index " + index + " (found " + lowers.Count + ")";
            }

            lower = lowers[index];
        }

        Bounds lowerBounds, newBounds;
        if (!ChestBounds.TryGetLocalBounds(lower.transform, out lowerBounds))
        {
            return "no bounds on the lower chest";
        }

        GameObject source = ModTestHooks.Prefab(prefab);
        if (!ChestBounds.TryGetLocalBounds(source.transform, out newBounds))
        {
            return "no bounds on " + prefab;
        }

        Vector3 top =
            lower.transform.TransformPoint(new Vector3(lowerBounds.center.x, lowerBounds.max.y, lowerBounds.center.z));
        Vector3 pos = top + Vector3.up * -newBounds.min.y;
        pos.x = top.x;
        pos.z = top.z;
        PlacedPieceHooks.PlaceReal(source, pos,
            ChestIdentity.IsChest(lower.gameObject) ? lower.transform.rotation : Quaternion.identity);
        ModLog.Verbose("ModTestHooks: stackNew " + prefab + " on " + onPrefab + " #" + index + " at " + pos);
        return "placed";
    }

    /// <summary>Does the chest placed by stackNew still exist (the game destroys a piece without support)?</summary>
    [TestHook("chestsnapping.stackedExists")]
    internal static bool StackedExists()
    {
        return _stacked != null;
    }

    /// <summary>Does the stacked chest have building support (WearNTear.HaveSupport)? False when it is gone.</summary>
    [TestHook("chestsnapping.stackedSupported")]
    internal static bool StackedSupported()
    {
        if (_stacked == null)
        {
            return _stacked != null;
        }

        WearNTear wear = _stacked.GetComponent<WearNTear>();
        return wear != null && Traverse.Create(wear).Method("HaveSupport").GetValue<bool>();
    }

    internal static Transform FindPoint(Transform root, int index)
    {
        string name = SnapLayout.Points[index].ObjectName;
        for (int i = 0; i < root.childCount; i++)
        {
            if (root.GetChild(i).name == name)
            {
                return root.GetChild(i);
            }
        }

        return null;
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

        Piece target = null;
        float best = float.MaxValue;
        if (onIndex >= 0)
        {
            if (onIndex < PlacedPieceHooks.Placed.Count && PlacedPieceHooks.Placed[onIndex] != null)
            {
                target = PlacedPieceHooks.Placed[onIndex].GetComponent<Piece>();
            }
        }
        else
        {
            foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
            {
                if (piece.GetComponent<ZNetView>() == null ||
                    ChestIdentity.GetPrefabName(piece.gameObject) != onPrefab)
                {
                    continue;
                }

                float d = Vector3.Distance(piece.transform.position, player.transform.position);
                if (d < best)
                {
                    target = piece;
                    best = d;
                }
            }
        }

        if (target == null)
        {
            return "no placed " + onPrefab + (onIndex >= 0 ? " #" + onIndex : "");
        }

        Transform targetPointTransform = FindPoint(target.transform, targetPoint);
        if (targetPointTransform == null)
        {
            return "target has no snap point " + targetPoint;
        }

        Vector3 aimAt = targetPointTransform.position;
        // look at the point from outside the chest, so the ray never crosses the chest first
        Vector3 outward = aimAt - target.transform.position;
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.0001f)
        {
            outward = player.transform.position - aimAt;
        }

        Vector3 from = aimAt + outward.normalized * 1.5f + Vector3.up * 1.2f;

        // a little inside the chest, so the ray lands on the chest and not on the floor next to a bottom corner
        Vector3 lift = aimAt.y < target.transform.position.y + 0.3f ? Vector3.up * 0.15f : Vector3.zero;
        aimAt += -outward.normalized * 0.12f + lift;
        Transform cam = GameCamera.instance.transform;
        Vector3 camPos = cam.position;
        Quaternion camRot = cam.rotation;
        cam.position = from;
        cam.rotation = Quaternion.LookRotation(aimAt - from);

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

        var p = Traverse.Create(player);
        GameObject previous = p.Field("m_placementGhost").GetValue<GameObject>();
        int previousSnap = p.Field("m_manualSnapPoint").GetValue<int>();
        int previousRotation = p.Field("m_placeRotation").GetValue<int>();
        try
        {
            p.Field("m_placementGhost").SetValue(ghost);
            p.Field("m_manualSnapPoint").SetValue(ghostPoint);
            p.Field("m_placeRotation").SetValue(rotation);
            p.Method("UpdatePlacementGhost", new[] { typeof(bool) }, new object[] { false }).GetValue();
            Physics.SyncTransforms();

            string status = p.Field("m_placementStatus").GetValue().ToString();
            Transform ghostPointTransform = FindPoint(ghost.transform, ghostPoint);
            float gap = ghostPointTransform == null
                ? -1f
                : Vector3.Distance(ghostPointTransform.position, targetPointTransform.position);

            int mask = p.Field("m_placeRayMask").GetValue<int>();
            float worst = 0f;
            var pairs = new StringBuilder();
            foreach (Collider mine in ghost.GetComponentsInChildren<Collider>())
            {
                foreach (Collider other in Physics.OverlapSphere(ghost.transform.position, 10f, mask))
                {
                    Vector3 dir;
                    float distance;
                    if (!Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation, other,
                            other.transform.position, other.transform.rotation, out dir, out distance))
                    {
                        continue;
                    }

                    worst = Mathf.Max(worst, distance);
                    pairs.Append(mine.name).Append(" x ").Append(other.name).Append("@").Append(
                            other.GetComponentInParent<Piece>() != null
                                ? other.GetComponentInParent<Piece>().name
                                : "-")
                        .Append(" d=").Append(distance.ToString("0.000")).Append("; ");
                }
            }

            var snappedTo = new StringBuilder();
            if (ghostPointTransform != null)
            {
                var pts = new List<Transform>();
                foreach (Piece other in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
                {
                    if (other.gameObject == ghost ||
                        Vector3.Distance(other.transform.position, ghost.transform.position) > 6f)
                    {
                        continue;
                    }

                    pts.Clear();
                    other.GetSnapPoints(pts);
                    for (int i = 0; i < pts.Count; i++)
                    {
                        if (Vector3.Distance(pts[i].position, ghostPointTransform.position) < 0.03f)
                        {
                            snappedTo.Append(other.name).Append("[").Append(i).Append("]y=")
                                .Append(pts[i].position.y.ToString("0.000")).Append(" ");
                        }
                    }
                }
            }

            var near = new StringBuilder();
            if (ghostPointTransform != null)
            {
                var all = new List<Transform>();
                var ps = new List<Piece>();
                Piece.GetSnapPoints(ghost.transform.position, 10f, all, ps);
                all.Sort((x, y) => Vector3.Distance(x.position, ghostPointTransform.position)
                    .CompareTo(Vector3.Distance(y.position, ghostPointTransform.position)));
                for (int i = 0; i < Mathf.Min(3, all.Count); i++)
                {
                    near.Append(all[i].GetComponentInParent<Piece>().name).Append(":").Append(all[i].name)
                        .Append(all[i].position.ToString("0.000")).Append(" d=")
                        .Append(Vector3.Distance(all[i].position, ghostPointTransform.position).ToString("0.000"))
                        .Append(" ; ");
                }
            }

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
            if (place && status == "Valid")
            {
                PlacedPieceHooks.PlaceReal(ModTestHooks.Prefab(prefab), ghost.transform.position,
                    ghost.transform.rotation);
                r += " | PLACED as #" + (PlacedPieceHooks.Placed.Count - 1);
            }

            ModLog.Verbose("ModTestHooks: snapPlacement " + prefab + "#" + ghostPoint + " on " + onPrefab + "#" +
                           targetPoint + " -> " + r);
            return r;
        }
        finally
        {
            cam.position = camPos;
            cam.rotation = camRot;
            p.Field("m_placementGhost").SetValue(previous);
            p.Field("m_manualSnapPoint").SetValue(previousSnap);
            p.Field("m_placeRotation").SetValue(previousRotation);
            GameObject marker = p.Field("m_placementMarkerInstance").GetValue<GameObject>();
            if (marker != null)
            {
                marker.SetActive(false);
            }

            Object.Destroy(ghost);
        }
    }
}
