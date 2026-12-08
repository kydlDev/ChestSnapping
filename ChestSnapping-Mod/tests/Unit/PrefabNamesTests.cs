// PrefabNamesTests.cs - The prefab-name lists of the config (comma separated, case-insensitive)

using System.Collections.Generic;
using System.Linq;
using ChestSnapping.Features.Snapping.Domain;

namespace ChestSnapping.Tests.Unit;

/// <summary>The prefab-name lists of the config (comma separated, case-insensitive).</summary>
[TestFixture]
public class PrefabNamesTests
{
    [Test]
    public void Parse_SplitsOnCommaAndSemicolon_TrimsAndDropsBlanks()
    {
        HashSet<string> set = PrefabNames.Parse(" a, b ;; c ,");
        Assert.That(set.OrderBy(x => x).ToArray(), Is.EqualTo(new[] { "a", "b", "c" }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Parse_EmptyText_GivesEmptySet(string csv)
    {
        Assert.That(PrefabNames.Parse(csv), Is.Empty);
    }

    [Test]
    public void Parse_IsCaseInsensitive()
    {
        // the set's own comparer is what is tested: Does.Contain would compare case-sensitively
#pragma warning disable NUnit2014
        Assert.That(PrefabNames.Parse("Piece_Chest").Contains("piece_chest"), Is.True);
#pragma warning restore NUnit2014
    }

    [TestCase("piece_chest_wood(Clone)", "piece_chest_wood")]
    [TestCase("piece_chest_wood", "piece_chest_wood")]
    [TestCase("(Clone)", "")]
    [TestCase(null, "")]
    public void StripClone_RemovesTheSuffixOnly(string input, string want)
    {
        Assert.That(PrefabNames.StripClone(input), Is.EqualTo(want));
    }

    [Test]
    public void Append_StartsAListOrExtendsIt()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PrefabNames.Append("", "x"), Is.EqualTo("x"));
            Assert.That(PrefabNames.Append("a, b,", "x"), Is.EqualTo("a, b, x"));
        }
    }

    [Test]
    public void Remove_DropsTheNameCaseInsensitive_KeepsTheRest()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PrefabNames.Remove("a, B, c", "b"), Is.EqualTo("a, c"));
            Assert.That(PrefabNames.Remove("a", "a"), Is.EqualTo(""));
            Assert.That(PrefabNames.Remove(null, "a"), Is.EqualTo(""));
        }
    }

    [Test]
    public void AppendThenRemove_RoundTrips()
    {
        string csv = PrefabNames.Append("one", "two");
        Assert.That(PrefabNames.Remove(csv, "two"), Is.EqualTo("one"));
    }
}
