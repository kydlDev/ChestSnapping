// SnappingBenchmarks.cs - Snap rules: the yaw alignment runs every frame while a chest ghost is held near ...

using BenchmarkDotNet.Attributes;
using ChestSnapping.Features.Snapping.Domain;
using ChestSnapping.Features.Stacking.Domain;

namespace ChestSnapping.Tests.Benchmarks;

/// <summary>
///     Snap rules: the yaw alignment runs every frame while a chest ghost is held near another chest; the name list
///     when a chest is placed.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class SnappingBenchmarks
{
    private string _csv, _name, _clone;
    private float _ghostYaw, _targetYaw;

    [GlobalSetup]
    public void Setup()
    {
        _ghostYaw = 237.4f;
        _targetYaw = -83.2f;
        _csv = "piece_chest, piece_chest_wood, piece_chest_private, piece_chest_blackmetal, Container";
        _name = "piece_chest_private";
        _clone = "piece_chest_wood(Clone)";
    }

    [Benchmark]
    public float AlignedYaw()
    {
        return ChestAlignment.AlignedYaw(_ghostYaw, _targetYaw);
    }

    [Benchmark]
    public float Delta()
    {
        return ChestAlignment.Delta(_ghostYaw, _targetYaw);
    }

    [Benchmark]
    public int ParseNames()
    {
        return PrefabNames.Parse(_csv).Count;
    }

    [Benchmark]
    public string StripClone()
    {
        return PrefabNames.StripClone(_clone);
    }

    [Benchmark]
    public string AppendName()
    {
        return PrefabNames.Append(_csv, _name);
    }

    [Benchmark]
    public string RemoveName()
    {
        return PrefabNames.Remove(_csv, _name);
    }

    [Benchmark]
    public bool NeedsSupportOverride()
    {
        return StackingRules.NeedsSupportOverride(_ghostYaw > 0f, _targetYaw < 0f, _ghostYaw > 200f);
    }
}
