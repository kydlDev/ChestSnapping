// AdjustmentKeysTests.cs - The naming and list rules of the per-prefab adjustments (config section "Offsets - ...

using System.Collections.Generic;
using ChestSnapping.Features.Adjustments.Domain;

namespace ChestSnapping.Tests.Unit;

/// <summary>
///     The naming and list rules of the per-prefab adjustments (config section "Offsets - prefab", entry names, the
///     AdjustedPrefabs list).
/// </summary>
[TestFixture]
public class AdjustmentKeysTests
{
    [Test]
    public void SectionOf_PutsThePrefabAfterThePrefix()
    {
        Assert.That(AdjustmentKeys.SectionOf("piece_chest_wood"), Is.EqualTo("Offsets - piece_chest_wood"));
    }

    [Test]
    public void SectionOf_TrimsTheNameAndTakesNull()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AdjustmentKeys.SectionOf("  MyMod_Crate "), Is.EqualTo("Offsets - MyMod_Crate"));
            Assert.That(AdjustmentKeys.SectionOf(null), Is.EqualTo("Offsets - "));
        }
    }

    [Test]
    public void PrefabOf_ReadsTheSectionBack()
    {
        Assert.That(AdjustmentKeys.PrefabOf("Offsets - MyMod_Crate"), Is.EqualTo("MyMod_Crate"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Prefabs")]
    [TestCase("adjust: lower_case_prefix")]
    [TestCase("Offsets - ")]
    public void PrefabOf_IsNullForASectionThatIsNotAnAdjustment(string section)
    {
        Assert.That(AdjustmentKeys.PrefabOf(section), Is.Null);
    }

    [TestCase("Shift", 0, "Shift X")]
    [TestCase("Shift", 1, "Shift Y")]
    [TestCase("Grow", 2, "Grow Z")]
    [TestCase("Grow", -5, "Grow X")]
    [TestCase("Grow", 9, "Grow Z")]
    public void AxisKey_NamesTheAxis(string group, int axis, string expected)
    {
        Assert.That(AdjustmentKeys.AxisKey(group, axis), Is.EqualTo(expected));
    }

    [TestCase(0, "Bottom Front Left", 0, "Point 1 Bottom Front Left X")]
    [TestCase(13, "Right Center", 2, "Point 14 Right Center Z")]
    [TestCase(4, "Top Front Left", 1, "Point 5 Top Front Left Y")]
    [TestCase(4, "Top Front Left", 7, "Point 5 Top Front Left Z")]
    public void PointKey_CountsFromOneLikeTheConsoleCommands(int index, string name, int axis, string expected)
    {
        Assert.That(AdjustmentKeys.PointKey(index, name, axis), Is.EqualTo(expected));
    }

    [TestCase("piece_chest_wood", true)]
    [TestCase("MyMod_Big-Crate.2", true)]
    [TestCase("  padded  ", true)]
    [TestCase("", false)]
    [TestCase("   ", false)]
    [TestCase(null, false)]
    [TestCase("two words", false)]
    [TestCase("a,b", false)]
    [TestCase("a;b", false)]
    [TestCase("a=b", false)]
    [TestCase("a[b", false)]
    [TestCase("a]b", false)]
    [TestCase("a\\b", false)]
    [TestCase("a\tb", false)]
    public void IsValidName_AcceptsOneWordWithoutConfigCharacters(string name, bool expected)
    {
        Assert.That(AdjustmentKeys.IsValidName(name), Is.EqualTo(expected));
    }

    [Test]
    public void IsValidName_StopsAtTheLongestName()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AdjustmentKeys.IsValidName(new string('a', AdjustmentKeys.MaxNameLength)), Is.True);
            Assert.That(AdjustmentKeys.IsValidName(new string('a', AdjustmentKeys.MaxNameLength + 1)), Is.False);
        }
    }

    [Test]
    public void ParseList_KeepsTheOrderAndDropsRepeatsAndBadNames()
    {
        List<string> names =
            AdjustmentKeys.ParseList("piece_chest_wood, bad name, MyMod_Crate ,PIECE_CHEST_WOOD;;, other");

        Assert.That(names, Is.EqualTo(new[] { "piece_chest_wood", "MyMod_Crate", "other" }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("  ,  ; ")]
    public void ParseList_IsEmptyForNothing(string text)
    {
        Assert.That(AdjustmentKeys.ParseList(text), Is.Empty);
    }

    [Test]
    public void JoinList_SeparatesWithCommaAndSpace()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AdjustmentKeys.JoinList(new[] { "a", "b", "c" }), Is.EqualTo("a, b, c"));
            Assert.That(AdjustmentKeys.JoinList(null), Is.EqualTo(""));
        }
    }

    [Test]
    public void AddName_AppendsAtTheEnd()
    {
        Assert.That(AdjustmentKeys.AddName("a, b", "c"), Is.EqualTo("a, b, c"));
    }

    [Test]
    public void AddName_KeepsTheListWhenTheNameIsAlreadyThere_AnyLetterCase()
    {
        Assert.That(AdjustmentKeys.AddName("a, MyMod_Crate", "mymod_crate"), Is.EqualTo("a, MyMod_Crate"));
    }

    [Test]
    public void AddName_KeepsTheListForABadName()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AdjustmentKeys.AddName("a", "two words"), Is.EqualTo("a"));
            Assert.That(AdjustmentKeys.AddName("a", null), Is.EqualTo("a"));
        }
    }

    [Test]
    public void AddName_TrimsTheName()
    {
        Assert.That(AdjustmentKeys.AddName("", "  crate  "), Is.EqualTo("crate"));
    }

    [Test]
    public void RemoveName_TakesTheNameOut_AnyLetterCase()
    {
        Assert.That(AdjustmentKeys.RemoveName("a, MyMod_Crate, c", " MYMOD_CRATE "), Is.EqualTo("a, c"));
    }

    [Test]
    public void RemoveName_KeepsTheListForAnUnknownOrNullName()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AdjustmentKeys.RemoveName("a, b", "z"), Is.EqualTo("a, b"));
            Assert.That(AdjustmentKeys.RemoveName("a, b", null), Is.EqualTo("a, b"));
        }
    }
}
