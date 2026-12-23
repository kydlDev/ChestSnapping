// LargeBaseTestHooks.cs - TEST ONLY: what does a changed setting cost in a big base?

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Infrastructure;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChestSnapping.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets a test with large amounts): builds a field of walls and chests and
///     times the refresh that runs after every changed setting.
/// </summary>
internal static class LargeBaseTestHooks
{
    private const int Columns = 40;
    private const int Decimals = 2;
    private const float FirstRowMetres = 6f;
    private const float SpacingMetres = 1.5f;

    private static readonly List<GameObject> Built = new();

    /// Puts `count` pieces of the prefab on the ground in front of the player. Expected outcome: "built N".
    [TestHook("chestsnapping.largeBuild")]
    private static string Build(string prefab, int count)
    {
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        for (int i = 0; source != null && i < count; i++)
        {
            int place = Built.Count;
            float dx = (place % Columns - Columns / 2f) * SpacingMetres;
            float dz = FirstRowMetres + place / Columns * SpacingMetres;
            Built.Add(Object.Instantiate(source, TestArena.InFront(dx, dz), Quaternion.identity));
        }

        string text = source != null ? "built " + count : "Failed: no prefab " + prefab;
        ModLog.Info($"LargeBase: {text}, {Built.Count} in all");
        return text;
    }

    /// The longest of `times` refreshes in milliseconds. Expected outcome: a small number.
    [TestHook("chestsnapping.largeRefreshMs")]
    private static double RefreshMs(int times)
    {
        var took = new List<double>();
        for (int i = 0; i < times; i++)
        {
            var watch = Stopwatch.StartNew();
            PrefabSets.Rebuild();
            ChestSnapPoints.RefreshAll();
            took.Add(watch.Elapsed.TotalMilliseconds);
        }

        double longest = took.Max();
        ModLog.Info(string.Format(CultureInfo.InvariantCulture,
            "LargeBase: {0} refreshes with {1} built piece(s): mean {2:0.00} ms, longest {3:0.00} ms", times,
            Built.Count, took.Average(), longest));
        return Math.Round(longest, Decimals);
    }

    /// How many of the built pieces have the mod's snap points.
    [TestHook("chestsnapping.largeWithPoints")]
    private static int WithPoints()
    {
        int with = Built.Count(go => go != null && ChestSnapPoints.HasPoints(go.transform));
        ModLog.Info($"LargeBase: {with} of {Built.Count} built piece(s) have snap points");
        return with;
    }

    /// Takes every built piece away again. Expected outcome: "cleared N".
    [TestHook("chestsnapping.largeClear")]
    private static string Clear()
    {
        int count = Built.Count(go => go != null);
        foreach (GameObject go in Built.Where(go => go != null))
        {
            ZNetScene.instance.Destroy(go);
        }

        Built.Clear();
        ModLog.Info($"LargeBase: cleared {count} piece(s)");
        return "cleared " + count;
    }
}
