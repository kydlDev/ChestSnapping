// SnapLocalization.cs - The snap point GameObjects are named with "$tokens" so the vanilla ...

using System.Collections.Generic;
using KydlCore.Common;

namespace ChestSnapping.Features.Snapping.Infrastructure;

/// <summary>
///     The snap point GameObjects are named with "$tokens" so the vanilla "$msg_snapping &lt;name&gt;" message
///     translates them. KydlCore Loc falls back to English for languages without a translation.
/// </summary>
internal static class SnapLocalization
{
    /// <summary>Registers the English names of the 14 snap points.</summary>
    internal static void Register()
    {
        var english = new Dictionary<string, string>();
        foreach (SnapDef def in SnapLayout.Points)
        {
            english[def.TokenKey] = def.EnglishName;
        }

        english["chestsnap_adjust_intro"] =
            "Fine-tune where the snap points of a chest sit. Add a prefab, open its block and type the numbers " +
            "(metres along the chest's own axes: X right, Y up, Z front). Shift moves all 14 points together, Grow " +
            "makes the snap box bigger (+) or smaller (-) on that axis, and each point has its own X / Y / Z offset. " +
            "The Visible Bounds checkbox of a prefab counts only while Global Visible Bounds is off (Prefabs tab).";
        english["chestsnap_adjust_none"] = "No prefab is adjusted yet.";
        english["chestsnap_adjust_add"] = "Add prefab";
        english["chestsnap_adjust_remove"] = "Remove";
        english["chestsnap_adjust_pick"] = "Pick a known chest...";
        english["chestsnap_adjust_unchanged"] = "no changes yet";
        english["chestsnap_adjust_shift"] = "shift {0}, {1}, {2}";
        english["chestsnap_adjust_grow"] = "grow {0}, {1}, {2}";
        english["chestsnap_adjust_points"] = "{0} point(s)";
        Loc.Register(english);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapLocalization.Register: {english.Count} English snap point name(s) added");
        }
    }
}
