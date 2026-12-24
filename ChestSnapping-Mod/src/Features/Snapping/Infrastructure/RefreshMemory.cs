// RefreshMemory.cs - What one refresh already knows about each prefab, so it is worked out once, not per piece.

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Features.Snapping.Infrastructure;

/// <summary>
///     What one refresh already knows about each prefab. Pieces of one prefab share all of it. Made new for every
///     refresh. A built piece is recognised by the prefab number the game keeps for it: reading the name of every wall
///     of a big base makes a new text each time and cost most of the refresh.
/// </summary>
internal sealed class RefreshMemory
{
    private readonly Dictionary<string, PrefabFacts> _byName = new();
    private readonly Dictionary<int, PrefabFacts> _byNumber = new();

    /// <summary>What is known about the prefab of this piece; worked out for the first piece of each prefab.</summary>
    internal PrefabFacts Of(Piece piece)
    {
        ZNetView view = piece.GetComponent<ZNetView>();
        ZDO data = view != null && view.IsValid() ? view.GetZDO() : null;
        PrefabFacts facts;
        if (data == null)
        {
            facts = ByName(piece.gameObject); // a preview of a piece has no number
        }
        else if (!_byNumber.TryGetValue(data.GetPrefab(), out facts))
        {
            facts = ByName(piece.gameObject);
            _byNumber[data.GetPrefab()] = facts;
        }
        else
        {
            // a piece of this prefab was looked at before
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("RefreshMemory.Of", RuleLog.StatusSeconds,
                $"RefreshMemory.Of: returns {facts.Name}, wanted {facts.Wanted}");
        }

        return facts;
    }

    private PrefabFacts ByName(GameObject go)
    {
        string name = ChestIdentity.GetPrefabName(go);
        PrefabFacts facts;
        if (!_byName.TryGetValue(name, out facts))
        {
            facts = new PrefabFacts(name, ChestIdentity.Wants(go));
            _byName[name] = facts;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("RefreshMemory.ByName", RuleLog.StatusSeconds,
                $"RefreshMemory.ByName: returns {facts.Name}, {_byName.Count} prefab(s) known");
        }

        return facts;
    }
}

/// <summary>One prefab in one refresh: does it get snap points, where, and does it need a body box?</summary>
internal sealed class PrefabFacts
{
    internal PrefabFacts(string name, bool wanted)
    {
        Name = name;
        Wanted = wanted;
        if (RuleLog.IsOn())
        {
            ModLog.Every("PrefabFacts", RuleLog.StatusSeconds, $"PrefabFacts: {name}, wanted {wanted}");
        }
    }

    internal string Name { get; }
    internal bool Wanted { get; }

    /// <summary>The positions of the points; null until a chest of the prefab was measured.</summary>
    internal Vector3[] Positions { get; private set; }

    /// <summary>True when a chest of the prefab was measured and needed no body box.</summary>
    internal bool NoBox { get; private set; }

    /// <summary>Keeps what the first chest of the prefab showed.</summary>
    internal void Keep(Vector3[] positions, bool hasBox)
    {
        Positions = positions;
        NoBox = !hasBox;
        if (RuleLog.IsOn())
        {
            ModLog.Every("PrefabFacts.Keep", RuleLog.StatusSeconds,
                $"PrefabFacts.Keep: {Name}, {positions.Length} position(s), body box {hasBox}");
        }
    }
}
