// PieceAwakePatch.cs - Piece.Awake runs for placed pieces AND for the placement ghost, so both the ...

using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Infrastructure;
using HarmonyLib;
using KydlCore.Common;

namespace ChestSnapping.Integrations.Harmony;

/// <summary>
///     Piece.Awake runs for placed pieces AND for the placement ghost, so both the thing you are holding and the things
///     already standing in the world get snap points. Doing it per instance (instead of editing prefabs at startup)
///     means modded chests registered late still work.
/// </summary>
[HarmonyPatch(typeof(Piece), "Awake")]
internal static class PieceAwakePatch
{
    internal static void Postfix(Piece __instance)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("PieceAwakePatch.Postfix", RuleLog.StatusSeconds,
                $"PieceAwakePatch.Postfix(__instance={__instance})");
        }

        ChestSnapPoints.Apply(__instance);
    }
}
