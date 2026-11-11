using System;
using System.Reflection;
using Core.Randomizing;
using Game.Core.Map.Generation;
using Game.Core.Mode;
using MonoMod.RuntimeDetour;

namespace UnsignedDirective.RandomGoals
{
    /// <summary>
    /// Detours RandomResearchShapeGenerator.Generate(int) to <see cref="RandomGoalGenerator"/>, but only
    /// while the loaded scenario is Unsigned Directive. Every other scenario goes straight to vanilla.
    /// </summary>
    /// <remarks>
    /// Two safety nets keep the goal line working no matter what:
    /// <list type="bullet">
    /// <item>If the game internals changed, <see cref="TryCreate"/> logs what is missing and installs nothing.</item>
    /// <item>If generation ever throws, the hook disables itself for the session and falls back to vanilla,
    /// since one failure means every call would fail the same way.</item>
    /// </list>
    /// </remarks>
    internal sealed class RandomGoalHook : IDisposable
    {
        private static readonly ModLogger Log = ModLogger.For("ros1");

        private readonly Hook _hook;
        private bool _isDisabled;

        private RandomGoalHook(MethodInfo generate)
        {
            _hook = new Hook(generate, new Func<Func<RandomResearchShapeGenerator, int, ShapeId>, RandomResearchShapeGenerator, int, ShapeId>(Detour));
        }

        /// <summary>
        /// Install the hook. Returns null (and logs why) if it could not be installed; the crystal goal line
        /// then simply stays vanilla.
        /// </summary>
        public static RandomGoalHook? TryCreate()
        {
            string? missing = GeneratorInternals.MissingMembers();
            if (missing != null)
            {
                Log.Error($"Game internals changed, not hooking the random goal line (missing: {missing}). Goals will be vanilla.");
                return null;
            }

            try
            {
                var hook = new RandomGoalHook(GeneratorInternals.GenerateMethod!);
                Log.Info("Hooked RandomResearchShapeGenerator.Generate (coloured parts + multi-colour crystal flood).");
                return hook;
            }
            catch (Exception exception)
            {
                Log.Error($"Could not hook RandomResearchShapeGenerator.Generate: {exception}");
                return null;
            }
        }

        public void Dispose()
        {
            _hook.Dispose();
        }

        private ShapeId Detour(Func<RandomResearchShapeGenerator, int, ShapeId> orig, RandomResearchShapeGenerator self, int level)
        {
            if (_isDisabled)
            {
                return orig(self, level);
            }

            GameMode? mode = GeneratorInternals.GetMode(self);
            if (mode?.Scenario == null || mode.Scenario.UniqueId.Id != UnsignedDirectiveMod.ScenarioId)
            {
                return orig(self, level);
            }

            try
            {
                return RandomGoalGenerator.Generate(self, mode, level);
            }
            catch (Exception exception)
            {
                _isDisabled = true;
                Log.Error($"Random goal generation failed at level {level}, falling back to vanilla for the rest of the session: {exception}");
                return orig(self, level);
            }
        }
    }
}
