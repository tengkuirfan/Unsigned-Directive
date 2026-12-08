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
    public class UnsignedDirectiveMod : IMod
    {
        internal static ILogger Logger { get; private set; } = null!;
        public static string ModName => "Unsigned Directive";

        public const string ScenarioId = "unsigned-directive";

        private static readonly ModLogger Log = ModLogger.Root;
        
        private readonly List<(string Name, IDisposable Resource)> _resources = new();
        private bool _isShutDown;

        public UnsignedDirectiveMod(ILogger logger)
        {
            Logger = logger;
            Log.Info("Initializing mod...");
            
            CustomGameDataRegistrar.DetailedLogging = true;

            var badge = Track("badge sprite", new OperatorBadge());
            CustomGameDataRegistrar.Register(helper =>
            {
                CodexEntries.RegisterAll(helper);
                badge.Register(helper);
            });

            var randomGoalHook = RandomGoalHook.TryCreate();
            if (randomGoalHook != null) Track("random goal hook", randomGoalHook);
            
            Application.quitting += OnQuitting;

            Log.Info("Mod initialized!");
        }

        public void Dispose()
        {
            Application.quitting -= OnQuitting;
            Shutdown("dispose");
        }

        private void OnQuitting() => Shutdown("quit");
        
        private T Track<T>(string name, T resource) where T : IDisposable
        {
            _resources.Add((name, resource));
            return resource;
        }
        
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
