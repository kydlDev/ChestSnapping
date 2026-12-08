// ModSettings.cs - Player config (BepInEx entries, bound once from Plugin.Awake). Everything here is ...

using System.Collections;
using System.Reflection;
using BepInEx.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Adjustments.Infrastructure;
using KydlCore.Common;

namespace ChestSnapping.Configuration;

/// <summary>
///     Player config (BepInEx entries, bound once from Plugin.Awake). Everything here is something a player may change.
///     Two functionalities, each with its own switch: [Prefabs] (which chests get snap points) and [Offsets] (where the
///     points sit).
/// </summary>
internal static class ModSettings
{
    private const int PairWidth = 2; // the orphaned entries array holds section, key, section, key ...

    /// <summary>
    ///     What <see cref="Old" /> returns when no moved entry holds a value: the switches default to on.
    /// </summary>
    private const bool OldDefault = true;

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    // [Prefabs]
    internal static ConfigEntry<bool> PrefabsEnable { get; private set; }
    internal static ConfigEntry<string> ExtraPrefabs { get; private set; }
    internal static ConfigEntry<string> ExcludedPrefabs { get; private set; }
    internal static ConfigEntry<bool> AutoDetectContainers { get; private set; }
    internal static ConfigEntry<float> SnapRange { get; private set; }
    internal static ConfigEntry<bool> AlignRotation { get; private set; }
    internal static ConfigEntry<bool> VisibleBounds { get; private set; }
    internal static ConfigEntry<bool> GlobalVisibleBounds { get; private set; }

    // [Offsets]
    internal static ConfigEntry<bool> OffsetsEnable { get; private set; }
    internal static ConfigEntry<string> AdjustedPrefabs { get; private set; }

    internal static ConfigEntry<string>
        Adjustments
    {
        get;
        private set;
    } // the one-line text of version 2.1; read once and moved into the per-prefab sections (hidden)

    // [Stacking]
    internal static ConfigEntry<bool> StackingEnable { get; private set; }

    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// <summary>Is the mod switched on ([General] Enable Mod)? Off means inert: no snap points on any chest.</summary>
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// <summary>Do chests get snap points? EnableMod and [Prefabs] Enable.</summary>
    internal static bool PrefabsOn => Functions.IsOn(On, PrefabsEnable == null || PrefabsEnable.Value);

    /// <summary>Are the saved point adjustments applied? EnableMod and [Offsets] Enable.</summary>
    internal static bool OffsetsOn => Functions.IsOn(On, OffsetsEnable == null || OffsetsEnable.Value);

    /// <summary>Can a chest be placed on another chest without planks? EnableMod and [Stacking] Enable.</summary>
    internal static bool StackingOn => Functions.IsOn(On, StackingEnable == null || StackingEnable.Value);

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old(c={c})");
        }

        // OrphanedEntries is not a public member of every BepInEx 5 build (ConfigTools.DropRemoved reaches it the same
        // way)
#pragma warning disable S3011 // OrphanedEntries is not public in every BepInEx 5 build (read only, see above)
        PropertyInfo orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
#pragma warning restore S3011
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += PairWidth)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            bool b;
            if (dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out b))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ModSettings.Old: returns {b}");
                }

                return b;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.Old:92", RuleLog.StatusSeconds,
                $"ModSettings.Old: returns {OldDefault} (no old entry) - inputs (c={c})");
        }

        return OldDefault;
    }

    /// <summary>Binds every entry. Called once, first thing after the log is ready.</summary>
    /// <param name="config">The plugin's config file.</param>
    internal static void Bind(ConfigFile config)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Bind(config={config})");
        }

        EnableMod = config.Bind("General", "Enable Mod", Old(config, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First(
                "Switches the whole mod on or off while playing. Off removes the snap points from every chest."));

        PrefabsEnable = config.Bind("General", "Enable Prefabs", Old(config, "Prefabs", "Enable"),
            "Give chests snap points so they take part in Valheim's snap system (Q / E while placing). Off removes " +
            "the snap points.");

        ExtraPrefabs = config.Bind("Prefabs", "ExtraPrefabs", "",
            "Comma-separated prefab names of additional chests/containers that should get snap points " +
            "(modded chests, or vanilla chests added in a future update). " +
            "Example: piece_chest_custom, MyMod_BigCrate. " +
            "Add a name here, then check the chest snaps in game.");

        ExcludedPrefabs = config.Bind("Prefabs", "ExcludedPrefabs", "",
            "Comma-separated prefab names that should NOT get snap points, even if they are in the built-in list " +
            "or matched by AutoDetectContainers.");

        AutoDetectContainers = config.Bind("Prefabs", "AutoDetectContainers", false,
            "If true, every buildable piece that has a Container component on its root object (and is not a ship or " +
            "cart) " +
            "automatically gets snap points. Handy for modded chests, but may also catch things you do not " +
            "consider a chest - use ExcludedPrefabs to opt those out.");

        SnapRange = config.Bind("Prefabs", "SnapRange", 1.0f,
            new ConfigDescription(
                "How close (metres) a snap point of the chest you hold has to be to a snap point of another piece " +
                "before it locks on. " +
                "Vanilla uses 0.5 for everything, which makes chests hard to snap; 1.0 finds the point sooner. Only " +
                "applies to chests (snap points on).",
                new AcceptableValueRange<float>(0.5f, 3f)));

        AlignRotation = config.Bind("Prefabs", "AlignRotation", true,
            "A chest that snaps to another chest takes over that chest's rotation (keeping the quarter turns you " +
            "chose), so chests that only touch along an edge " +
            "or a face are not refused for overlapping by a few degrees. Off: you rotate it yourself like in vanilla.");

        VisibleBounds = config.Bind("Prefabs", "VisibleBounds", true,
            "Measure the chest box from its colliders AND its closed, visible meshes (not the open lid), because " +
            "some chests (for example the Grausten chest) have a collider " +
            "much smaller than what you see, so chests overlapped. Off: colliders only, like version 1. Which chests " +
            "follow this: see Global Visible Bounds.");

        GlobalVisibleBounds = config.Bind("Prefabs", "Global Visible Bounds", true,
            "On: every chest follows the VisibleBounds setting above. Off: each prefab with an 'Offsets - <prefab>' " +
            "section uses its own 'Visible Bounds' entry (F6 > Offsets), " +
            "and every other chest uses VisibleBounds. So with this off and VisibleBounds off, only the prefabs you " +
            "switched on measure their visible meshes.");

        OffsetsEnable = config.Bind("General", "Enable Offsets", Old(config, "Offsets", "Enable"),
            "Apply the per-prefab adjustments (the Offsets - <prefab> sections) to where the snap points sit. Off " +
            "uses the measured chest box as it is.");

        AdjustedPrefabs = config.Bind("Offsets", "AdjustedPrefabs", "",
            "The prefabs whose snap points you adjust, separated by commas (for example: piece_chest_wood, " +
            "MyMod_Crate). Each prefab in this list gets its own section " +
            "'Offsets - <prefab>' in this file and its own block in the F6 'Offsets' tab, with Shift (moves all " +
            "points together), Grow (makes the snap box bigger or smaller) " +
            "and one X / Y / Z offset for each of the 14 snap points. All distances are in metres along the chest's " +
            "own axes (+X right, +Y up, +Z front); " +
            "'.' is always the decimal separator. Add a prefab in the F6 tab, or type its name here; removing a name " +
            "removes its section.");

        // read once at start: whatever text is in this entry is moved into the 'Offsets - <prefab>' sections and the
        // entry is emptied; it is not shown in the menus
        Adjustments = config.Bind("Offsets", "PrefabAdjustments", "",
            new ConfigDescription(
                "Single-line adjustments (prefab: shift=x,y,z grow=x,y,z p5=x,y,z; next prefab ...). Moved into the " +
                "per-prefab sections when the game starts.",
                null, new ConfigurationManagerAttributes { Browsable = false }));

        SnapAdjustments.Initialize(config);

        StackingEnable = config.Bind("General", "Enable Stacking", Old(config, "Stacking", "Enable"),
            "Lets you place a chest on top of (or next to) another chest without a plank or floor in between. " +
            "Vanilla refuses it because chests do not count as a building support. Works for the chests of [Prefabs] " +
            "(built-in, ExtraPrefabs, auto-detected). " +
            "Off: vanilla behaviour.");

        DebugLog = config.Bind("DebugLog", "Enable", false,
            "Writes detailed lines to the BepInEx log (for bug reports). Leave off for normal play.");
    }
}
