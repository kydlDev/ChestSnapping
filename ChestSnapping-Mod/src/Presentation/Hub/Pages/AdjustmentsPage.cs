// AdjustmentsPage.cs - The F6 "Adjustments" tab (user, 2026-11-27): the prefabs whose snap points are ...

#pragma warning disable S4055 // D-030: player-facing English texts of this mod, the mod has no ResourceManager
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ChestSnapping.Core;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChestSnapping.Presentation.Hub.Pages;

/// <summary>
///     The F6 "Adjustments" tab (user, 2026-11-27): the prefabs whose snap points are adjusted, one under the other
///     with a line between them. Each prefab is a block with its name, a short summary, a button that opens / closes
///     its numbers and a Remove button; the numbers are the entries of its config section "Offsets - &lt;prefab&gt;"
///     drawn by the hub's own settings page (Shift X / Y / Z, Grow X / Y / Z, 14 points with X / Y / Z each), so a
///     change is saved and applied at once. A row at the top adds a prefab (pick a known chest, or type any prefab
///     name). Drawing only: the rules are in AdjustmentKeys, the storage in SnapAdjustments.
/// </summary>
internal static class AdjustmentsPage
{
    private const string PickText = "Pick a known chest...";
    private const long PollMs = 500;

    /// <summary>The page. The hub puts it under the tab row.</summary>
    /// <param name="config">The plugin's config file (the sections are drawn from it).</param>
    /// <returns>The root element; it rebuilds itself when a prefab is added or removed.</returns>
    internal static VisualElement Build(ConfigFile config)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsPage.Build(config={config})");
        }

        var root = new VisualElement { name = "chestsnap-adjustments" };
        root.style.flexShrink = 0;
        var open = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Fill(root, config, open, "");

        // live (user, 2026-11-27): a prefab added or removed anywhere else (the F1 manager, the cfg file, a console
        // command) shows up here without reopening the tab;
        // the list text is compared twice a second and the page is drawn again only when the prefabs changed (a block
        // you opened stays open) Fill keeps the drawn list in root.userData, so the buttons of the page (which draw it
        // again themselves) do not make the timer draw it twice
        root.schedule.Execute(() =>
        {
            string now = AdjustmentKeys.JoinList(SnapAdjustments.Names());
            if (!string.Equals(now, root.userData as string, StringComparison.Ordinal))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        $"AdjustmentsPage: the prefab list changed from '{root.userData}' to '{now}' - page drawn " +
                        $"again");
                }

                Fill(root, config, open, "");
            }
        }).Every(PollMs);

        {
            VisualElement returnedAt32 = root;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"AdjustmentsPage.Build: returns the page with {root.childCount} child element(s) (line 67)");
            }

            return returnedAt32;
        }
    }

    private static void Fill(VisualElement root, ConfigFile config, HashSet<string> open, string typed)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsPage.Fill(open={open.Count} open, typed={typed})");
        }

        root.Clear();
        root.Add(UiControls.Note(
            "Fine-tune where the snap points of a chest sit. Add a prefab, open its block and type the numbers " +
            "(metres along the chest's own axes: X right, Y up, Z front). " +
            "Shift moves all 14 points together, Grow makes the snap box bigger (+) or smaller (-) on that axis, and " +
            "each point has its own X / Y / Z offset. The Visible Bounds checkbox of a prefab counts only while " +
            "Global Visible Bounds is off (Prefabs tab)."));
        root.Add(AddRow(root, config, open, typed));

        List<string> names = SnapAdjustments.Names();
        if (names.Count == 0)
        {
            root.Add(UiControls.Note("No prefab is adjusted yet."));
        }

        foreach (string name in names)
        {
            root.Add(Separator());
            root.Add(Block(root, config, open, name));
        }

        root.userData = AdjustmentKeys.JoinList(names);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AdjustmentsPage.Fill: {names.Count} prefab block(s) drawn: {string.Join(", ", names.ToArray())}");
        }
    }

    private static VisualElement AddRow(VisualElement root, ConfigFile config, HashSet<string> open, string typed)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsPage.AddRow(typed={typed})");
        }

        string text = typed;
        TextField field = UiControls.TextField(text, AdjustmentKeys.MaxNameLength, v => text = v);
        field.style.minWidth = 220;
        field.style.flexGrow = 1; // the add row fills the width of the window

        var known = new List<string>();
        foreach (string p in PrefabSets.Included)
        {
            if (SnapAdjustments.Names().FindIndex(n => string.Equals(n, p, StringComparison.OrdinalIgnoreCase)) < 0)
            {
                known.Add(p);
            }
        }

        known.Sort(StringComparer.OrdinalIgnoreCase);

        Action<string> add = name =>
        {
            if (SnapAdjustments.Add(name))
            {
                open.Add(name.Trim());
                Fill(root, config, open, "");
            }
            else
            {
                ModLog.Warn("AdjustmentsPage: '" + name +
                            "' cannot be added (a prefab name is one word without spaces, commas, = [ ] or ;).");
            }
        };

        VisualElement pick =
            UiControls.Dropdown(known, PickText, n => n == PickText ? PickText : n, chosen => add(chosen));
        pick.style.minWidth = 300;
        pick.style.flexGrow = 1;
        {
            VisualElement returnedAt96 = UiControls.Line(
                pick,
                field,
                UiControls.Button("Add prefab", () => add(text), true));
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"AdjustmentsPage.AddRow: returns the add row ({known.Count} known chest(s) to pick from) (line " +
                    $"96)");
            }

            return returnedAt96;
        }
    }

    private static VisualElement Block(VisualElement root, ConfigFile config, HashSet<string> open, string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsPage.Block(name={name}, open={open.Contains(name)})");
        }

        var block = new VisualElement();
        block.style.flexShrink = 0;

        var body = new VisualElement();
        body.style.flexShrink = 0;
        bool built = false;
        Action<bool> show = on =>
        {
            if (on && !built)
            {
                body.Add(KyHub.ConfigEntries(config, AdjustmentKeys.SectionOf(name)));
                built = true;
            }

            body.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        };

        bool isOpen = open.Contains(name);
        Button toggle = null;
        toggle = UiControls.Button((isOpen ? "v  " : ">  ") + name, () =>
        {
            bool now = !open.Contains(name);
            if (now)
            {
                open.Add(name);
            }
            else
            {
                open.Remove(name);
            }

            toggle.text = (now ? "v  " : ">  ") + name;
            show(now);
        });

        block.Add(UiControls.Line(
            toggle,
            UiControls.Note(Summary(SnapAdjustments.Get(name))),
            UiControls.Button("Remove", () =>
            {
                SnapAdjustments.Remove(name);
                open.Remove(name);
                Fill(root, config, open, "");
            })));
        block.Add(body);
        show(isOpen);
        {
            VisualElement returnedAt146 = block;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AdjustmentsPage.Block: returns the block of {name} (open {isOpen}) (line 224)");
            }

            return returnedAt146;
        }
    }

    /// <summary>
    ///     What an adjustment holds, in one line for the block header: "shift 0,0.05,0, grow 0.1,0,0, 2 point(s)", or
    ///     "no changes yet".
    /// </summary>
    internal static string Summary(PrefabAdjust adj)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsPage.Summary(adj={adj})");
        }

        if (adj == null || adj.IsEmpty)
        {
            {
                const string returnedAt156 = "no changes yet";
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"AdjustmentsPage.Summary: returns {returnedAt156} (line 248)");
                }

                return returnedAt156;
            }
        }

        var parts = new List<string>();
        if (adj.Shift != Vector3.zero)
        {
            parts.Add("shift " + SnapAdjustText.Num(adj.Shift.x) + ", " + SnapAdjustText.Num(adj.Shift.y) + ", " +
                      SnapAdjustText.Num(adj.Shift.z));
        }

        if (adj.Grow != Vector3.zero)
        {
            parts.Add("grow " + SnapAdjustText.Num(adj.Grow.x) + ", " + SnapAdjustText.Num(adj.Grow.y) + ", " +
                      SnapAdjustText.Num(adj.Grow.z));
        }

        if (adj.Points.Count > 0)
        {
            parts.Add(adj.Points.Count + " point(s)");
        }

        {
            string returnedAt164 = string.Join("; ", parts.ToArray());
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AdjustmentsPage.Summary: returns {returnedAt164} (line 277)");
            }

            return returnedAt164;
        }
    }

    private static VisualElement Separator()
    {
        const int height = 2;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AdjustmentsPage.Separator(): a line of {height} px between two prefab blocks");
        }

        var line = new VisualElement();
        line.style.height = height;
        line.style.flexShrink = 0;
        line.style.marginTop = 12;
        line.style.marginBottom = 6;
        line.style.backgroundColor = UiKit.Border;
        {
            VisualElement returnedAt176 = line;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AdjustmentsPage.Separator: returns the line (height {height}) (line 302)");
            }

            return returnedAt176;
        }
    }
}
