using System;
using System.Collections.Generic;
using CustomGameDataLoader;
using UnityEngine;
using UnsignedDirective.Badge;
using UnsignedDirective.Codex;
using UnsignedDirective.RandomGoals;
using ILogger = Core.Logging.ILogger;

namespace UnsignedDirective
{
    /// Entry point for Unsigned Directive.
    ///
    /// The scenario itself (scenarios/unsigned-directive.json) is pure data. This assembly adds
    /// what data alone can't:
    /// - <see cref="CodexEntries"/>: new Vortex LTD codex pages, injected into GameData through
    ///   CustomGameDataLoader before the scenario json is parsed.
    /// - <see cref="OperatorBadge"/>: the badge artwork the scenario awards.
    /// - <see cref="RandomGoalHook"/>: both random goal lines (ROS0 stacking, ROS1 crystallise and swap),
    ///   active only inside this scenario.
    ///
    /// Do not rename this class. CustomGameDataLoader resolves "#include:UnsignedDirectiveMod@path"
    /// in the scenario json by looking up the <see cref="IMod"/> type by its short name.
    public class UnsignedDirectiveMod : IMod
    {
        internal static ILogger Logger { get; private set; } = null!;
        public static string ModName => "Unsigned Directive";

        /// ScenarioData.UniqueId of scenarios/unsigned-directive.json.
        public const string ScenarioId = "unsigned-directive";

        private static readonly ModLogger Log = ModLogger.Root;

        // everything this mod puts into the engine, torn down in reverse order on shutdown
        private readonly List<(string Name, IDisposable Resource)> _resources = new();
        private bool _isShutDown;

        public UnsignedDirectiveMod(ILogger logger)
        {
            Logger = logger;
            Log.Info("Initializing mod...");

            // lists every registered id in the mod log - handy when a codex page shows up blank
            CustomGameDataRegistrar.DetailedLogging = true;

            // the registrar freezes once GameData is built, so this has to happen in the constructor.
            // the callback itself runs later, when the game builds GameData.
            var badge = Track("badge sprite", new OperatorBadge());
            CustomGameDataRegistrar.Register(helper =>
            {
                CodexEntries.RegisterAll(helper);
                badge.Register(helper);
            });

            var randomGoalHook = RandomGoalHook.TryCreate();
            if (randomGoalHook != null) Track("random goal hook", randomGoalHook);

            // the game never calls IMod.Dispose on quit. without this, the hook and the
            // HideAndDontSave sprite outlive Unity's shutdown and the game freezes on exit.
            Application.quitting += OnQuitting;

            Log.Info("Mod initialized!");
        }

        public void Dispose()
        {
            Application.quitting -= OnQuitting;
            Shutdown("dispose");
        }

        private void OnQuitting()
        {
            Shutdown("quit");
        }

        /// Register something that must be released on shutdown.
        private T Track<T>(string name, T resource) where T : IDisposable
        {
            _resources.Add((name, resource));
            return resource;
        }

        /// Release everything in reverse order of creation. Each step is logged before it runs,
        /// so if shutdown ever hangs again the last "shutdown:" line in Player.log names the culprit.
        private void Shutdown(string reason)
        {
            if (_isShutDown) return;
            _isShutDown = true;

            for (var i = _resources.Count - 1; i >= 0; i--)
            {
                var (name, resource) = _resources[i];
                Log.Info($"shutdown ({reason}): releasing {name}");
                try
                {
                    resource.Dispose();
                }
                catch (Exception exception)
                {
                    Log.Error($"shutdown ({reason}): releasing {name} failed: {exception}");
                }
            }
            _resources.Clear();

            Log.Info($"shutdown ({reason}): done");
        }
    }
}
