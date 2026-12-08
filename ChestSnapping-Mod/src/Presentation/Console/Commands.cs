// Commands.cs - Shared helpers for the chestsnap_* console commands

#pragma warning disable S4055 // D-030: player-facing English texts of this mod, the mod has no ResourceManager
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Adjustments.Infrastructure;
using ChestSnapping.Features.Snapping.Domain;
using ChestSnapping.Features.Snapping.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace ChestSnapping.Presentation.Console;

/// <summary>Shared helpers for the chestsnap_* console commands.</summary>
internal static class CommandUtil
{
    internal static void Print(string text)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CommandUtil.Print(text={text})");
        }

        global::Console.instance.Print(text);
    }

    /// <summary>Accepts "0.05" and "0,05", whatever the OS language is.</summary>
    internal static bool TryParseFloat(string s, out float value)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("CommandUtil.TryParseFloat", RuleLog.StatusSeconds, $"CommandUtil.TryParseFloat(s={s})");
        }

        bool parsed = float.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
            out value);
        if (RuleLog.IsOn())
        {
            ModLog.Every("CommandUtil.TryParseFloat:25", RuleLog.StatusSeconds,
                $"CommandUtil.TryParseFloat: returns {parsed}");
        }

        return parsed;
    }

    /// <summary>Reads three numbers from args[start..start+2].</summary>
    internal static bool TryParseVector(string[] args, int start, out Vector3 v)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("CommandUtil.TryParseVector", RuleLog.StatusSeconds,
                $"CommandUtil.TryParseVector(args={args}, start={start})");
        }

        v = Vector3.zero;
        float x = 0f, y = 0f, z = 0f;
        bool enough = args != null && args.Length >= start + 3;
        bool parsed = enough &&
                      TryParseFloat(args[start], out x) &&
                      TryParseFloat(args[start + 1], out y) &&
                      TryParseFloat(args[start + 2], out z);
        if (parsed)
        {
            v = new Vector3(x, y, z);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CommandUtil.TryParseVector:87", RuleLog.StatusSeconds,
                $"CommandUtil.TryParseVector: returns {parsed}, v={v} - inputs (args={args?.Length ?? 0} word(s), " +
                $"start={start})");
        }

        return parsed;
    }

    internal static string Fmt(Vector3 v)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CommandUtil.Fmt(v={v})");
        }

        string text = "(" + SnapAdjustText.Num(v.x) + ", " + SnapAdjustText.Num(v.y) + ", " +
                      SnapAdjustText.Num(v.z) + ")";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CommandUtil.Fmt: returns {text}");
        }

        return text;
    }

    /// <summary>Returns the prefab's real spelling if it is loaded (names are matched case-insensitively).</summary>
    internal static string ResolvePrefabName(string typed)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CommandUtil.ResolvePrefabName(typed={typed})");
        }

        typed = typed.Trim();
        string resolved = LoadedPrefabName(typed) ?? typed;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CommandUtil.ResolvePrefabName: returns {resolved}");
        }

        return resolved;
    }

    /// <summary>The loaded prefab whose name matches <paramref name="typed" /> ignoring case, else null.</summary>
    private static string LoadedPrefabName(string typed)
    {
        string found = null;
        GameObject[] prefabs = ZNetScene.instance != null
            ? ZNetScene.instance.m_prefabs.ToArray()
            : Array.Empty<GameObject>();
        foreach (GameObject p in prefabs)
        {
            if (p != null && string.Equals(p.name, typed, StringComparison.OrdinalIgnoreCase))
            {
                found = p.name;
                break;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CommandUtil.LoadedPrefabName: returns {found ?? "null"} for '{typed}' " +
                           $"({prefabs.Length} prefabs searched)");
        }

        return found;
    }

    /// <summary>Every buildable container prefab that is currently loaded (for tab completion).</summary>
    internal static List<string> ContainerPrefabNames()
    {
        if (ZNetScene.instance == null)
        {
            List<string> empty = new();
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"CommandUtil.ContainerPrefabNames: returns {empty.Count} names (no scene yet)");
            }

            return empty;
        }

        return ZNetScene.instance.m_prefabs
            .Where(p => p != null && p.GetComponent<Piece>() != null && p.GetComponent<Container>() != null)
            .Select(p => p.name)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Tells the user when an adjustment is saved for a prefab that does not (yet) get snap points.</summary>
    internal static void NoteIfInactive(string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CommandUtil.NoteIfInactive(name={name})");
        }

        if (!ModSettings.PrefabsOn)
        {
            Print("Note: snap points are switched off right now ([General] Enable Mod / [Prefabs] Enable).");
        }
        else if (!ModSettings.OffsetsOn)
        {
            Print("Note: adjustments are switched off right now ([Offsets] Enable); they are saved but not applied.");
        }
        else
        {
            // both features are on: no note
        }

        if (ZNetScene.instance != null)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(name);

            if (prefab == null)
            {
                Print("Note: no prefab named '" + name + "' is loaded right now - check the spelling.");
            }
            else if (ChestIdentity.Source(prefab) == null)
            {
                Print("Note: '" + name + "' has no snap points yet. Run: chestsnap_add " + name);
            }
            else
            {
                // the prefab already has snap points: no note
            }

            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"CommandUtil.NoteIfInactive: returns - inputs (name={name})");
            }

            return;
        }

        if (!PrefabSets.Included.Contains(name))
        {
            Print("Note: '" + name + "' has no snap points yet. Run: chestsnap_add " + name);
        }
    }
}

/// <summary>
///     chestsnap_list [filter] - shows buildable container prefabs and whether they currently get snap points.
/// </summary>
internal class ListContainersCommand : KyCommand
{
    private const int NameColumnWidth = 32;

    public override string Name => "chestsnap_list";

    public override string Help =>
        "Lists buildable container prefabs and whether they have snap points. Usage: chestsnap_list [name filter]";

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ListContainersCommand.Run(args={args})");
        }

        if (ZNetScene.instance == null)
        {
            CommandUtil.Print("Load into a world first (prefabs are not available in the main menu).");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ListContainersCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        string filter = args != null && args.Length > 0 ? args[0] : null;

        List<string> rows = BuildRows(filter);

        CommandUtil.Print("Buildable containers (" + rows.Count + "):");
        foreach (string row in rows)
        {
            CommandUtil.Print("  " + row);
        }

        CommandUtil.Print("Add one with: chestsnap_add <prefab_name>");
    }

    /// <summary>One sorted line per buildable container prefab whose name contains the filter.</summary>
    private static List<string> BuildRows(string filter)
    {
        var rows = new List<string>();
        foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
        {
            if (!IsListed(prefab, filter))
            {
                continue;
            }

            string source = ChestIdentity.Source(prefab);
            string state = source != null ? "snap points (" + source + ")" : "-";
            string note = ChestIdentity.IsPlainContainer(prefab) ? "" : "  [ship/cart]";
            string adjusted = SnapAdjustments.Get(prefab.name) != null ? "  [adjusted]" : "";

            rows.Add(prefab.name.PadRight(NameColumnWidth) + state + note + adjusted);
        }

        rows.Sort(StringComparer.OrdinalIgnoreCase);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ListContainersCommand.BuildRows: returns {rows.Count} row(s) for filter '{filter}'");
        }

        return rows;
    }

    /// <summary>A buildable piece that stores items and matches the optional name filter.</summary>
    private static bool IsListed(GameObject prefab, string filter)
    {
        bool listed = prefab != null && prefab.GetComponent<Piece>() != null &&
                      prefab.GetComponent<Container>() != null;
        bool matches = string.IsNullOrEmpty(filter) ||
                       (prefab != null && prefab.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
        bool result = listed && matches;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ListContainersCommand.IsListed: returns {result} (listed={listed}, matches={matches})");
        }

        return result;
    }

    public override List<string> Options()
    {
        List<string> names = CommandUtil.ContainerPrefabNames();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ListContainersCommand.CommandOptionList: returns {names}");
        }

        return names;
    }
}

/// <summary>
///     chestsnap_add &lt;prefab&gt; - appends a prefab to the ExtraPrefabs config entry (saved to the .cfg).
/// </summary>
internal class AddPrefabCommand : KyCommand
{
    public override string Name => "chestsnap_add";

    public override string Help =>
        "Adds a chest/container prefab to the snapping list (saved in the config). Usage: chestsnap_add <prefab_name>";

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AddPrefabCommand.Run(args={args})");
        }

        if (args == null || args.Length < 1)
        {
            CommandUtil.Print("Usage: chestsnap_add <prefab_name>   (see chestsnap_list)");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AddPrefabCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        string name = CommandUtil.ResolvePrefabName(args[0]);

        if (PrefabSets.Included.Contains(name))
        {
            CommandUtil.Print("'" + name + "' already gets snap points.");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AddPrefabCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        if (ZNetScene.instance != null && ZNetScene.instance.GetPrefab(name) == null)
        {
            CommandUtil.Print("Warning: no prefab named '" + name +
                              "' is currently loaded. Adding it anyway (names are case-insensitive).");
        }

        ModSettings.ExtraPrefabs.Value = PrefabNames.Append(ModSettings.ExtraPrefabs.Value, name);

        CommandUtil.Print("Added '" + name + "'. Existing chests update right away.");
        CommandUtil.Print(
            "Tune where the points sit with chestsnap_show on / chestsnap_grow / chestsnap_shift / chestsnap_point.");
    }

    public override List<string> Options()
    {
        var options = CommandUtil.ContainerPrefabNames().Where(n => !PrefabSets.Included.Contains(n)).ToList();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AddPrefabCommand.CommandOptionList: {options.Count} container prefab(s) not snapped yet");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AddPrefabCommand.Options: returns {options}");
        }

        return options;
    }
}

/// <summary>chestsnap_remove &lt;prefab&gt; - takes a prefab back out of the ExtraPrefabs config entry.</summary>
internal class RemovePrefabCommand : KyCommand
{
    public override string Name => "chestsnap_remove";

    public override string Help =>
        "Removes a prefab you added with chestsnap_add (or typed into ExtraPrefabs). Usage: chestsnap_remove " +
        "<prefab_name>";

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RemovePrefabCommand.Run(args={args})");
        }

        if (args == null || args.Length < 1)
        {
            CommandUtil.Print("Usage: chestsnap_remove <prefab_name>");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"RemovePrefabCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        string name = CommandUtil.ResolvePrefabName(args[0]);

        if (!PrefabSets.ExtraSet.Contains(name))
        {
            if (PrefabSets.Included.Contains(name))
            {
                CommandUtil.Print("'" + name +
                                  "' is a built-in chest. To turn it off, put it in ExcludedPrefabs in the config.");
            }
            else
            {
                CommandUtil.Print("'" + name + "' is not on the extra list.");
            }

            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"RemovePrefabCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        ModSettings.ExtraPrefabs.Value = PrefabNames.Remove(ModSettings.ExtraPrefabs.Value, name);

        CommandUtil.Print("Removed '" + name + "'. Existing chests update right away.");
        if (SnapAdjustments.Get(name) != null)
        {
            CommandUtil.Print("Its saved adjustments are kept; clear them with: chestsnap_reset " + name);
        }
    }

    public override List<string> Options()
    {
        var options = PrefabSets.ExtraSet.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RemovePrefabCommand.CommandOptionList: {options.Count} extra prefab(s)");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RemovePrefabCommand.Options: returns {options}");
        }

        return options;
    }
}

// ------------------------------------------------------------------------------------------ Adjusting where the snap
// points sit ------------------------------------------------------------------------------------------

/// <summary>Common code for chestsnap_shift and chestsnap_grow (both take a prefab and three numbers).</summary>
internal abstract class BoxAdjustCommand : KyCommand
{
    protected abstract string What { get; }
    protected abstract string Explanation { get; }

    public override string Help =>
        Explanation + " Usage: " + Name + " <prefab_name> <x> <y> <z>   (meters; 0 0 0 clears it)";

    protected abstract void Set(PrefabAdjust adj, Vector3 value);

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BoxAdjustCommand.Run(args={args})");
        }

        Vector3 v;

        if (args == null || args.Length < 4 || !CommandUtil.TryParseVector(args, 1, out v))
        {
            CommandUtil.Print("Usage: " + Name +
                              " <prefab_name> <x> <y> <z>   (meters in the chest's own axes: +X right, +Y up, +Z " +
                              "front)");
            CommandUtil.Print(Explanation);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BoxAdjustCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        string name = CommandUtil.ResolvePrefabName(args[0]);
        Vector3 value = v;
        SnapAdjustments.Edit(name, a => Set(a, value));

        CommandUtil.Print(name + ": " + What +
                          (value == Vector3.zero ? " cleared." : " = " + CommandUtil.Fmt(value) + "."));
        CommandUtil.NoteIfInactive(name);
    }

    public override List<string> Options()
    {
        List<string> names = CommandUtil.ContainerPrefabNames();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BoxAdjustCommand.CommandOptionList: returns {names}");
        }

        return names;
    }
}

/// <summary>chestsnap_shift &lt;prefab&gt; x y z - moves all 14 points together.</summary>
internal class ShiftCommand : BoxAdjustCommand
{
    public override string Name => "chestsnap_shift";
    protected override string What => "shift";

    protected override string Explanation =>
        "Moves all snap points of a chest together (use when the chest's box is off-center).";

    protected override void Set(PrefabAdjust adj, Vector3 value)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ShiftCommand.Set(adj={adj}, value={value})");
        }

        adj.Shift = value;
    }
}

/// <summary>chestsnap_grow &lt;prefab&gt; x y z - makes the snap box bigger/smaller.</summary>
internal class GrowCommand : BoxAdjustCommand
{
    public override string Name => "chestsnap_grow";
    protected override string What => "grow";

    protected override string Explanation =>
        "Adds to the snap box's half-size per axis: 0.05 = 10 cm bigger on that axis, negative shrinks it (use when " +
        "the collider is oversized).";

    protected override void Set(PrefabAdjust adj, Vector3 value)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GrowCommand.Set(adj={adj}, value={value})");
        }

        adj.Grow = value;
    }
}

/// <summary>chestsnap_point &lt;prefab&gt; &lt;point&gt; x y z - offsets a single snap point.</summary>
internal class PointCommand : KyCommand
{
    private const int VectorArg = 2; // <prefab> <point> <x> <y> <z>: the vector starts at the third argument

    public override string Name => "chestsnap_point";

    public override string Help =>
        "Offsets one snap point of a chest. <point> is 1-14 (the Q/E order) or a name like top_front_left. " +
        "Usage: chestsnap_point <prefab_name> <point> <x> <y> <z>   (meters; 0 0 0 clears it)";

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PointCommand.Run(args={args})");
        }

        int idx;
        Vector3 offset;
        if (!TryReadArgs(args, out idx, out offset))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"PointCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        string name = CommandUtil.ResolvePrefabName(args[0]);

        SnapAdjustments.Edit(name, a =>
        {
            if (offset == Vector3.zero)
            {
                a.Points.Remove(idx);
            }
            else
            {
                a.Points[idx] = offset;
            }
        });

        string label = idx + 1 + " (" + SnapLayout.Points[idx].EnglishName + ")";
        CommandUtil.Print(name + ": point " + label +
                          (offset == Vector3.zero ? " offset cleared." : " offset = " + CommandUtil.Fmt(offset) + "."));
        CommandUtil.NoteIfInactive(name);
    }

    /// <summary>
    ///     Reads "&lt;prefab&gt; &lt;point&gt; x y z"; prints the reason and gives false when it is wrong.
    /// </summary>
    private static bool TryReadArgs(string[] args, out int index, out Vector3 value)
    {
        index = 0;
        value = Vector3.zero;
        string problem = null;
        if (args == null || args.Length < 5)
        {
            CommandUtil.Print("Usage: chestsnap_point <prefab_name> <point> <x> <y> <z>");
            problem = "<point> is 1-14 (Q/E order) or a name such as top_front_left. See: chestsnap_info <prefab_name>";
        }
        else if (!SnapLayout.TryFindPoint(args[1], out index))
        {
            problem = "Unknown point '" + args[1] +
                      "'. Use 1-14 or a name such as top_front_left (see chestsnap_info).";
        }
        else if (!CommandUtil.TryParseVector(args, VectorArg, out value))
        {
            problem = "Could not read x y z as numbers.";
        }
        else
        {
            // all three parts are fine
        }

        if (problem != null)
        {
            CommandUtil.Print(problem);
        }

        bool ok = problem == null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PointCommand.TryReadArgs: returns {ok} (index={index}, value={value})");
        }

        return ok;
    }

    public override List<string> Options()
    {
        List<string> names = CommandUtil.ContainerPrefabNames();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PointCommand.CommandOptionList: returns {names}");
        }

        return names;
    }
}

/// <summary>chestsnap_reset &lt;prefab&gt; [point] - clears adjustments again.</summary>
internal class ResetCommand : KyCommand
{
    public override string Name => "chestsnap_reset";

    public override string Help =>
        "Clears the saved adjustments of a chest, or only those of one point. Usage: chestsnap_reset <prefab_name> " +
        "[point]";

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ResetCommand.Run(args={args})");
        }

        string name;
        int idx;
        if (!TryReadArgs(args, out name, out idx))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ResetCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        if (idx >= 0)
        {
            SnapAdjustments.Edit(name, a => a.Points.Remove(idx));
            CommandUtil.Print(name + ": offset of point " + (idx + 1) + " (" + SnapLayout.Points[idx].EnglishName +
                              ") cleared.");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ResetCommand.Run: returns - point {idx + 1} of {name} cleared");
            }

            return;
        }

        SnapAdjustments.Edit(name, a =>
        {
            a.Shift = Vector3.zero;
            a.Grow = Vector3.zero;
            a.Points.Clear();
        });
        CommandUtil.Print(name + ": all adjustments cleared.");
    }

    /// <summary>
    ///     Reads "&lt;prefab&gt; [point]"; point is -1 for none. Prints the reason and gives false when wrong.
    /// </summary>
    private static bool TryReadArgs(string[] args, out string name, out int point)
    {
        name = null;
        point = -1;
        string problem = null;
        if (args == null || args.Length < 1)
        {
            problem = "Usage: chestsnap_reset <prefab_name> [point]";
        }
        else
        {
            name = CommandUtil.ResolvePrefabName(args[0]);
            if (SnapAdjustments.Get(name) == null)
            {
                problem = "'" + name + "' has no saved adjustments.";
            }
            else if (args.Length >= 2 && !SnapLayout.TryFindPoint(args[1], out point))
            {
                problem = "Unknown point '" + args[1] + "'. Use 1-14 or a name such as top_front_left.";
            }
            else
            {
                // the prefab has adjustments and the point (if any) is known
            }
        }

        if (problem != null)
        {
            CommandUtil.Print(problem);
        }

        bool ok = problem == null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ResetCommand.TryReadArgs: returns {ok} (name={name}, point={point})");
        }

        return ok;
    }

    public override List<string> Options()
    {
        List<string> names = CommandUtil.ContainerPrefabNames();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ResetCommand.CommandOptionList: returns {names}");
        }

        return names;
    }
}

/// <summary>
///     chestsnap_info &lt;prefab&gt; - prints the measured box, the adjustments and where each point ends up.
/// </summary>
internal class InfoCommand : KyCommand
{
    public override string Name => "chestsnap_info";

    public override string Help =>
        "Shows a chest's measured snap box, its adjustments and the final position of each snap point. Usage: " +
        "chestsnap_info <prefab_name>";

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InfoCommand.Run(args={args})");
        }

        GameObject prefab;
        if (!TryFindPrefab(args, out prefab))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"InfoCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        string name = prefab.name;
        CommandUtil.Print(name + "  -  snap points: " + (ChestIdentity.Source(prefab) ?? "none (not on the list)"));

        Bounds bounds;
        if (!ChestBounds.TryGetLocalBounds(prefab.transform, out bounds))
        {
            CommandUtil.Print("  No colliders or meshes found, so no snap points can be placed.");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"InfoCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        PrefabAdjust adj = ChestSnapPoints_Adjust(name);

        CommandUtil.Print("  Measured box: center " + CommandUtil.Fmt(bounds.center) + "  size " +
                          CommandUtil.Fmt(bounds.size));
        CommandUtil.Print("  shift " + CommandUtil.Fmt(adj.Shift) + "   grow " + CommandUtil.Fmt(adj.Grow));
        CommandUtil.Print("  Local positions (after adjustments):");

        PrintPositions(ChestBounds.ComputePositions(bounds, SnapAdjustments.Active(name)), adj);
    }

    /// <summary>Prints one line per snap point, marking the ones that carry their own offset.</summary>
    private static void PrintPositions(Vector3[] positions, PrefabAdjust adj)
    {
        for (int i = 0; i < positions.Length; i++)
        {
            string line = "  " + (i + 1) + "  " + SnapLayout.Points[i].EnglishName + "  " +
                          CommandUtil.Fmt(positions[i]);

            Vector3 extra;
            if (adj.Points.TryGetValue(i, out extra))
            {
                line += "   [point offset " + CommandUtil.Fmt(extra) + "]";
            }

            CommandUtil.Print(line);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InfoCommand.PrintPositions: printed {positions.Length} line(s)");
        }
    }

    /// <summary>
    ///     Finds the loaded prefab named by the first argument; prints the reason and gives false if none.
    /// </summary>
    private static bool TryFindPrefab(string[] args, out GameObject prefab)
    {
        prefab = null;
        string problem = null;
        if (args == null || args.Length < 1)
        {
            problem = "Usage: chestsnap_info <prefab_name>";
        }
        else if (ZNetScene.instance == null)
        {
            problem = "Load into a world first (prefabs are not available in the main menu).";
        }
        else
        {
            string typed = CommandUtil.ResolvePrefabName(args[0]);
            prefab = ZNetScene.instance.GetPrefab(typed);
            if (prefab == null)
            {
                problem = "No prefab named '" + typed + "' is loaded. Try chestsnap_list.";
            }
        }

        if (problem != null)
        {
            CommandUtil.Print(problem);
        }

        bool found = problem == null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InfoCommand.TryFindPrefab: returns {found} (prefab={prefab})");
        }

        return found;
    }

    private static PrefabAdjust ChestSnapPoints_Adjust(string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InfoCommand.ChestSnapPoints_Adjust(name={name})");
        }

        PrefabAdjust adjust = SnapAdjustments.Get(name) ?? new PrefabAdjust();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InfoCommand.ChestSnapPoints_Offsets - returns {adjust} (line 499)");
        }

        return adjust;
    }

    public override List<string> Options()
    {
        List<string> names = CommandUtil.ContainerPrefabNames();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InfoCommand.CommandOptionList: returns {names}");
        }

        return names;
    }
}

/// <summary>chestsnap_show [on|off] - draws a sphere on every snap point so adjustments are visible.</summary>
internal class ShowCommand : KyCommand
{
    private static readonly string[] OnWords = { "on", "1", "true" };
    private static readonly string[] OffWords = { "off", "0", "false" };

    public override string Name => "chestsnap_show";

    public override string Help =>
        "Shows/hides small spheres on all chest snap points (yellow = corners, cyan = face centers). Usage: " +
        "chestsnap_show [on|off]";

    public override void Run(string[] args)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ShowCommand.Run(args={args})");
        }

        bool? wanted = ParseToggle(args);
        if (wanted == null)
        {
            CommandUtil.Print("Usage: chestsnap_show [on|off]");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ShowCommand.Run: returns - inputs (args={args})");
            }

            return;
        }

        bool on = wanted.Value;
        SnapMarkers.SetEnabled(on);
        CommandUtil.Print("Snap point markers " + (on ? "on" : "off") + ".");
    }

    /// <summary>
    ///     on/off/1/0/true/false, or the opposite of now when no argument; null when it is not understood.
    /// </summary>
    private static bool? ParseToggle(string[] args)
    {
        bool? wanted = !SnapMarkers.Enabled;
        if (args != null && args.Length > 0)
        {
            wanted = Word(args[0].Trim().ToLowerInvariant());
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ShowCommand.ParseToggle: returns {wanted?.ToString() ?? "null"}");
        }

        return wanted;
    }

    /// <summary>true for on / 1 / true, false for off / 0 / false, null for anything else.</summary>
    private static bool? Word(string word)
    {
        bool? result = null;
        if (Array.IndexOf(OnWords, word) >= 0)
        {
            result = true;
        }
        else if (Array.IndexOf(OffWords, word) >= 0)
        {
            result = false;
        }
        else
        {
            // not a switch word: the caller prints the usage
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ShowCommand.Word: returns {result?.ToString() ?? "null"} for '{word}'");
        }

        return result;
    }

    public override List<string> Options()
    {
        var choices = new List<string> { "on", "off" };
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ShowCommand.CommandOptionList: returns {choices}");
        }

        return choices;
    }
}
