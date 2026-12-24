// RefreshMemory.cs - What one refresh already knows about each prefab, so it is worked out once, not per piece.

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Snapping.Infrastructure;

/// <summary>
///     What one refresh already knows about each prefab: whether it gets snap points, where they sit, and that its
///     colliders need no body box. Pieces of one prefab share all of it. Made new for every refresh.
/// </summary>
internal sealed class RefreshMemory
{
    private readonly HashSet<string> _noBox = new();
    private readonly Dictionary<string, Vector3[]> _positions = new();
    private readonly Dictionary<string, bool> _wanted = new();

    /// <summary>Does this prefab get snap points? Asked once per prefab.</summary>
    internal bool Wants(string prefabName, GameObject go)
    {
        bool wanted;
        if (!_wanted.TryGetValue(prefabName, out wanted))
        {
            wanted = ChestIdentity.Wants(go);
            _wanted[prefabName] = wanted;
            if (RuleLog.IsOn())
            {
                ModLog.Every("RefreshMemory.Wants", RuleLog.StatusSeconds,
                    $"RefreshMemory.Wants: {prefabName} wants snap points {wanted}");
            }
        }

        return wanted;
    }

    /// <summary>The positions of the prefab's points, once a chest of it was measured.</summary>
    internal bool TryPositions(string prefabName, out Vector3[] positions)
    {
        bool known = _positions.TryGetValue(prefabName, out positions);
        if (RuleLog.IsOn())
        {
            ModLog.Every("RefreshMemory.TryPositions", RuleLog.StatusSeconds,
                $"RefreshMemory.TryPositions: returns {known} for {prefabName}");
        }

        return known;
    }

    /// <summary>Keeps what the first chest of a prefab showed.</summary>
    internal void Keep(string prefabName, Vector3[] positions, bool hasBox)
    {
        _positions[prefabName] = positions;
        if (!hasBox)
        {
            _noBox.Add(prefabName);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("RefreshMemory.Keep", RuleLog.StatusSeconds,
                $"RefreshMemory.Keep: {prefabName}, {positions.Length} position(s), body box {hasBox}");
        }
    }

    /// <summary>True when a chest of this prefab was measured and needed no body box.</summary>
    internal bool NeedsNoBox(string prefabName)
    {
        bool noBox = _noBox.Contains(prefabName);
        if (RuleLog.IsOn())
        {
            ModLog.Every("RefreshMemory.NeedsNoBox", RuleLog.StatusSeconds,
                $"RefreshMemory.NeedsNoBox: returns {noBox} for {prefabName}");
        }

        return noBox;
    }
}
