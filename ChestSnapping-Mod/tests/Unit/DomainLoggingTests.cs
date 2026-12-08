// DomainLoggingTests.cs - Runs the pure Domain rules with the debug log switched on, so the log branches run too.

using System.Collections.Generic;
using ChestSnapping.Core;
using ChestSnapping.Features.Adjustments.Domain;
using ChestSnapping.Features.Snapping.Domain;
using ChestSnapping.Features.Stacking.Domain;

namespace ChestSnapping.Tests.Unit;

/// <summary>
///     The rules write a throttled debug line per call and per return. In the other tests the sink is off, so those
///     lines never run; here the sink is on and the answers must stay exactly the same.
/// </summary>
[TestFixture]
public sealed class DomainLoggingTests
{
    [SetUp]
    public void ConnectLog()
    {
        _lines.Clear();
        RuleLog.Sink = _lines.Add;
        RuleLog.DebugOn = () => true;
    }

    [TearDown]
    public void DisconnectLog()
    {
        RuleLog.Sink = null;
        RuleLog.DebugOn = null;
    }

    private readonly List<string> _lines = new();

    [TestCase(true, false, null, false)]
    [TestCase(false, true, null, true)]
    [TestCase(false, true, false, false)]
    [TestCase(false, false, true, true)]
    public void VisibleBounds_Effective_WithLoggingOn_KeepsTheAnswer(bool global, bool value, bool? own, bool want)
    {
        Assert.That(VisibleBoundsRules.Effective(global, value, own), Is.EqualTo(want));
    }

    [TestCase(true, true, false, true)]
    [TestCase(true, false, false, false)]
    [TestCase(false, true, false, false)]
    public void Stacking_NeedsSupportOverride_WithLoggingOn_KeepsTheAnswer(bool ghost, bool hit, bool supports,
        bool want)
    {
        Assert.That(StackingRules.NeedsSupportOverride(ghost, hit, supports), Is.EqualTo(want));
    }

    [Test]
    public void ChestAlignment_WithLoggingOn_KeepsTheAnswers()
    {
        Assert.That(ChestAlignment.Delta(10f, 350f), Is.EqualTo(20f).Within(0.001f));
        Assert.That(ChestAlignment.AlignedYaw(92f, 90f), Is.EqualTo(90f).Within(0.001f));
        Assert.That(ChestAlignment.AlignedYaw(0f, 180f), Is.Not.NaN);
        Assert.That(ChestAlignment.Delta(0f, 0f), Is.EqualTo(0f));
    }

    [Test]
    public void AdjustmentKeys_WithLoggingOn_KeepsTheAnswers()
    {
        Assert.That(AdjustmentKeys.PrefabOf(AdjustmentKeys.SectionOf("piece_chest")), Is.EqualTo("piece_chest"));
        Assert.That(AdjustmentKeys.PrefabOf("Other section"), Is.Empty.Or.Null);
        Assert.That(AdjustmentKeys.AxisKey("Offset", 0), Is.Not.Empty);
        Assert.That(AdjustmentKeys.PointKey(1, "Top", 2), Is.Not.Empty);
        Assert.That(AdjustmentKeys.IsValidName("piece_chest"), Is.True);
        Assert.That(AdjustmentKeys.IsValidName(""), Is.False);
        Assert.That(AdjustmentKeys.IsValidName(new string('x', AdjustmentKeys.MaxNameLength + 1)), Is.False);
        Assert.That(AdjustmentKeys.ParseList("a, b;c"), Is.EquivalentTo(new[] { "a", "b", "c" }));
        Assert.That(AdjustmentKeys.ParseList(""), Is.Empty);
        string joined = AdjustmentKeys.JoinList(new[] { "a", "b" });
        Assert.That(AdjustmentKeys.ParseList(joined), Is.EqualTo(new[] { "a", "b" }));
        string added = AdjustmentKeys.AddName("a", "b");
        Assert.That(AdjustmentKeys.ParseList(added), Is.EqualTo(new[] { "a", "b" }));
        Assert.That(AdjustmentKeys.ParseList(AdjustmentKeys.AddName(added, "a")), Is.EqualTo(new[] { "a", "b" }));
        Assert.That(AdjustmentKeys.ParseList(AdjustmentKeys.RemoveName(added, "a")), Is.EqualTo(new[] { "b" }));
        Assert.That(AdjustmentKeys.ParseList(AdjustmentKeys.RemoveName(added, "zzz")), Is.EqualTo(new[] { "a", "b" }));
        Assert.That(_lines, Is.Not.Empty);
    }
}
