// SnapLocalization.cs - The snap point GameObjects are named with "$tokens" so the vanilla ...

using System.Collections.Generic;
using ChestSnapping.Core;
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

        Loc.Register(english);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SnapLocalization.Register: {english.Count} English snap point name(s) added");
        }
    }
}
