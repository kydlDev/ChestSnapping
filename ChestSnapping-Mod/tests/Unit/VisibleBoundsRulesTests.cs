// VisibleBoundsRulesTests.cs - Which prefabs measure their visible meshes: Global Visible Bounds, ...

using ChestSnapping.Features.Adjustments.Domain;
using ChestSnapping.Features.Snapping.Domain;

namespace ChestSnapping.Tests.Unit;

/// <summary>
///     Which prefabs measure their visible meshes: Global Visible Bounds, VisibleBounds and the prefab's own entry.
/// </summary>
[TestFixture]
public class VisibleBoundsRulesTests
{
    // global, globalValue, prefabValue (null = no section), expected
    [TestCase(true, true, null, true)]
    [TestCase(true, false, null, false)]
    [TestCase(true, true, true, true)]
    [TestCase(true, true, false, true)]
    [TestCase(true, false, true, false)]
    [TestCase(true, false, false, false)]
    [TestCase(false, false, true, true)]
    [TestCase(false, false, false, false)]
    [TestCase(false, false, null, false)]
    [TestCase(false, true, null, true)]
    [TestCase(false, true, true, true)]
    [TestCase(false, true, false, false)]
    public void Effective_FollowsTheGlobalValueOrThePrefabsOwn(bool global, bool globalValue, bool? prefabValue,
        bool expected)
    {
        Assert.That(VisibleBoundsRules.Effective(global, globalValue, prefabValue), Is.EqualTo(expected));
    }

    [Test]
    public void Effective_OnlyThePrefabWithItsOwnSwitchOn_WhenGlobalAndVisibleBoundsAreOff()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(VisibleBoundsRules.Effective(false, false, true), Is.True, "the prefab with its own switch on");
            Assert.That(VisibleBoundsRules.Effective(false, false, null), Is.False, "a prefab without a section");
            Assert.That(VisibleBoundsRules.Effective(false, false, false), Is.False,
                "a prefab with its own switch off");
        }
    }

    [Test]
    public void VisibleBoundsKey_IsTheEntryName()
    {
        Assert.That(AdjustmentKeys.VisibleBoundsKey, Is.EqualTo("Visible Bounds"));
    }
}
