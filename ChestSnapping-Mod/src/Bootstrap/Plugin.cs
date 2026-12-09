// Plugin.cs - Adds vanilla-style "snappoint" children to chests/containers so they take part in ...

#pragma warning disable S4055 // D-030: player-facing English texts of this mod, the mod has no ResourceManager
using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using ChestSnapping.Bootstrap;
using ChestSnapping.Configuration;
using ChestSnapping.Core;
using ChestSnapping.Features.Snapping.Infrastructure;
using ChestSnapping.Integrations.Api;
using ChestSnapping.Integrations.Harmony;
using ChestSnapping.Presentation.Console;
using HarmonyLib;
using KydlCore.Common;

// Sonar S3904: the assembly carries a version (the shared build turns the generated assembly info off); same number as
// ModVersion
[assembly: AssemblyVersion(Plugin.ModVersion + ".0")]

namespace ChestSnapping.Bootstrap;

/// <summary>
///     Adds vanilla-style "snappoint" children to chests/containers so they take part in Valheim's built-in snap
///     system. Q/E (TabLeft/TabRight) cycling and the "Snapping: ..." message are 100% vanilla
///     (Player.UpdatePlacementGhost) - this mod only supplies the snap points. Order in Awake matters: log first, then
///     the config, then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
[BepInDependency(KydlCore.Bootstrap.Plugin.ModGuid,
    "1.2.3")] // the KY hub (manifest: KydlDev-KydlCore-1.2.3, same version)
// Network check: ModSync.cs (KydlCore 1.2.0 KyNetwork, ClientOnly - MIGRATION_PLAN part 0).
public sealed class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes (it is the config file name: BepInEx/config/com.kydldev.ChestSnapping.cfg). ModVersion =
    // manifest.json version_number = newest CHANGELOG heading (tests check it).
    internal const string ModGuid = "com.kydldev.ChestSnapping";
    internal const string ModName = "ChestSnapping";
    private const string KydlToolsGuid = "com.kydldev.KydlTools";
    internal const string ModVersion = "2.1.3";
    private ConfigReloader _cfgWatcher;

    private Harmony _harmony;
    private ModInstaller _installer;

    // Config events can fire off the main thread; Unity API must only be touched on the main thread.
    private volatile bool _refreshQueued;

    private void Awake()
    {
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");

        ModSettings.Bind(Config);

        int adminShared =
            ModSync.ShareAdminOnly(Config); // network check + server-decided settings (KydlCore KyNetwork)
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (PROJECT_RULES 8, KydlCore D-103)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        _cfgWatcher = new ConfigReloader(Config);
        PrefabSets.Rebuild();
        SnapLocalization.Register();

        _installer = new ModInstaller(Config);
        bool installed = _installer.Install();
        Config.SettingChanged += (s, e) => _refreshQueued = true;
        ModLog.Verbose("Plugin: ModInstaller " + (installed ? "installed" : "reported a problem"));

        _harmony = new Harmony(ModGuid);
        bool patched = PatchInstaller.Apply(_harmony, typeof(Plugin).Assembly);
        ModLog.Info(ModName + " ready" + (patched ? "" : " (patching failed, see the log)"));
    }

    // user, 2026-11-16 (PROJECT_RULES 33): the console commands exist only while the developer's KydlTools is loaded.
    // Checked in Start (after every plugin has loaded), NOT with a BepInDependency: KydlTools soft-depends on this mod,
    // so a dependency back is a "Cyclic Dependency" and BepInEx loads nothing.
    private void Start()
    {
        if (Chainloader.PluginInfos.ContainsKey(KydlToolsGuid))
        {
            KyCommands.Add(new ListContainersCommand());
            KyCommands.Add(new AddPrefabCommand());
            KyCommands.Add(new RemovePrefabCommand());
            KyCommands.Add(new ShiftCommand());
            KyCommands.Add(new GrowCommand());
            KyCommands.Add(new PointCommand());
            KyCommands.Add(new ResetCommand());
            KyCommands.Add(new InfoCommand());
            KyCommands.Add(new ShowCommand());
            ModLog.Verbose("Plugin: KydlTools (" + KydlToolsGuid + ") is loaded - console commands registered");
        }
        else
        {
            ModLog.Verbose("Plugin: KydlTools (" + KydlToolsGuid + ") is not loaded - no console commands (" +
                           Chainloader.PluginInfos.Count + " plugins loaded)");
        }
    }

    private void Update()
    {
        if (_cfgWatcher != null)
        {
            _cfgWatcher.Tick();
        }

        bool apiChanged = ChestRegistry.TakeRefreshRequest();
        if (!_refreshQueued && !apiChanged)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Plugin.Update:108", RuleLog.StatusSeconds,
                    $"Plugin.Update: returns nothing to refresh (queued {_refreshQueued}, api " +
                    $"changed {apiChanged})");
            }

            return;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("Plugin.Update: refreshing the loaded chests (queued " + _refreshQueued + ", api changed " +
                           apiChanged + ")");
        }

        _refreshQueued = false;

        if (_installer != null)
        {
            _installer.Refresh();
        }

        PrefabSets.Rebuild();
        ChestSnapPoints.RefreshAll();
    }

    private void OnDestroy()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.OnDestroy: disposing (harmony={_harmony}, installer={_installer})");
        }

        Dispose();
    }

    /// <summary>Releases the config watcher, the installer and the Harmony patches (Unity calls OnDestroy).</summary>
    public void Dispose()
    {
        if (_cfgWatcher != null)
        {
            _cfgWatcher.Dispose();
            _cfgWatcher = null;
        }

        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        bool unpatched = _harmony != null;
        if (unpatched)
        {
            _harmony.UnpatchSelf();
            _harmony = null;
        }

        ModLog.Verbose("Plugin: destroyed (patches removed " + unpatched + ", installer released " +
                       (_installer == null) + ")");
    }
}
