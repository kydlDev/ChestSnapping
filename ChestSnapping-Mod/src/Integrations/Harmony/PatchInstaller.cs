// PatchInstaller.cs - Applies the mod's Harmony patches (patching lives in Integrations/Harmony)

using System.Reflection;
using ChestSnapping.Core;
using HarmonyLib;
using KydlCore.Common;

namespace ChestSnapping.Integrations.Harmony;

/// <summary>Applies the mod's Harmony patches (patching lives in Integrations/Harmony).</summary>
internal static class PatchInstaller
{
    /// <summary>
    ///     Applies every [HarmonyPatch] class of this assembly. Expected outcome: true when the patching ran without an
    ///     exception and at least one game method is patched.
    /// </summary>
    /// <param name="harmony">The Harmony instance of this mod.</param>
    /// <param name="assembly">The assembly that holds the patch classes.</param>
    /// <returns>True when patching worked.</returns>
    internal static bool Apply(HarmonyLib.Harmony harmony, Assembly assembly)
    {
        int count = 0;
        bool patched = false;
        try
        {
            harmony.PatchAll(assembly);
            foreach (MethodBase m in harmony.GetPatchedMethods())
            {
                count++;
                ModLog.Verbose("PatchInstaller: patched " + m.DeclaringType + "." + m.Name);
            }

            patched = count > 0;
            ModLog.Verbose("PatchInstaller: Harmony patched " + count + " method(s), returns " + patched);
            return patched;
        }
        catch (HarmonyException e)
        {
            ModLog.Error("PatchInstaller: Harmony PatchAll failed - chests get no snap points. " + e.GetType().Name +
                         ": " + e.Message);
            // a failed PatchAll counts as not patched, whatever it managed before the exception: patched stays false
            if (RuleLog.IsOn())
            {
                ModLog.Every("PatchInstaller.Apply:37", RuleLog.StatusSeconds,
                    $"PatchInstaller.Apply: returns {patched} after {count} patched method(s) - inputs " +
                    $"(harmony={harmony}, assembly={assembly})");
            }

            return patched;
        }
    }
}
