// PrefabNamesLoggingTests.cs - PrefabNames writes its debug lines (RuleLog) and the answers stay the same with logging
// on

using System.Collections.Generic;
using System.Linq;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Domain;

namespace ChestSnapping.Tests.Unit;

/// <summary>
///     The debug lines of the pure code run only when RuleLog is connected (in the game: [DebugLog] Enable). These
///     tests connect it, so the logging branches run, and check that every method names its result in a line.
/// </summary>
[TestFixture]
public class PrefabNamesLoggingTests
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

    [Test]
    public void Parse_WithLoggingOn_ReturnsTheSameSet()
    {
        // the per-call line is throttled (once per key and 2 s), so only the answer is asserted here
        HashSet<string> set = PrefabNames.Parse("Chest, barrel;Pot");

        Assert.That(set, Is.EquivalentTo(new[] { "Chest", "barrel", "Pot" }));
    }

    [Test]
    public void StripClone_WithLoggingOn_CutsTheSuffix()
    {
        string stripped = PrefabNames.StripClone("piece_chest(Clone)");

        Assert.That(stripped, Is.EqualTo("piece_chest"));
    }

    [Test]
    public void Append_WithLoggingOn_AddsTheName_AndLogsTheResult()
    {
        string csv = PrefabNames.Append("a, b", "c");

        Assert.That(PrefabNames.Parse(csv), Is.EquivalentTo(new[] { "a", "b", "c" }));
        Assert.That(_lines.Any(l => l.Contains("Append")), Is.True, string.Join(" | ", _lines));
    }

    [Test]
    public void Append_WithLoggingOn_KeepsAnExistingNameOnce()
    {
        string csv = PrefabNames.Append("a, b", "B");

        Assert.That(PrefabNames.Parse(csv).Count, Is.EqualTo(2));
        Assert.That(_lines.Any(l => l.Contains("Append")), Is.True, string.Join(" | ", _lines));
    }

    [Test]
    public void Remove_WithLoggingOn_TakesTheNameOut_AndLogsTheResult()
    {
        string csv = PrefabNames.Remove("a, b, c", "B");

        Assert.That(PrefabNames.Parse(csv), Is.EquivalentTo(new[] { "a", "c" }));
        Assert.That(_lines.Any(l => l.Contains("Remove")), Is.True, string.Join(" | ", _lines));
    }

    [Test]
    public void Remove_WithLoggingOn_AnUnknownNameChangesNothing()
    {
        string csv = PrefabNames.Remove("a, b", "z");

        Assert.That(PrefabNames.Parse(csv), Is.EquivalentTo(new[] { "a", "b" }));
        Assert.That(_lines.Any(l => l.Contains("Remove")), Is.True, string.Join(" | ", _lines));
    }

    [Test]
    public void BlankInput_WithLoggingOn_GivesEmptyAnswers()
    {
        Assert.That(PrefabNames.Parse(null), Is.Empty);
        Assert.That(PrefabNames.Parse("  "), Is.Empty);
        Assert.That(PrefabNames.StripClone(null), Is.Null.Or.Empty);
        Assert.That(PrefabNames.Remove(null, "a"), Is.Null.Or.Empty);
        Assert.That(_lines, Is.Not.Empty);
    }
}
