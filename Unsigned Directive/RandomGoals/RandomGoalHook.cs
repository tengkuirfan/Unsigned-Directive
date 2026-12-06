using System;
using System.Reflection;
using MonoMod.RuntimeDetour;

namespace UnsignedDirective.RandomGoals
{
    internal sealed class RandomGoalHook : IDisposable
    {
        private static readonly ModLogger Log = ModLogger.For("ros1");

        private readonly Hook _hook;
        private bool _isDisabled;

        private RandomGoalHook(MethodInfo generate)
        {
            _hook = new Hook(generate,
                new Func<Func<RandomResearchShapeGenerator, int, ShapeId>, RandomResearchShapeGenerator, int, ShapeId>(
                    Detour));
        }

        /// Install the hook.
        public static RandomGoalHook? TryCreate()
        {
            var missing = GeneratorInternals.MissingMembers();
            if (missing != null)
            {
                Log.Error($"Game internals changed, not hooking the random goal line (missing: {missing}). Goals will be vanilla.");
                return null;
            }

            try
            {
                var hook = new RandomGoalHook(GeneratorInternals.GenerateMethod!);
                Log.Info("Hooked RandomResearchShapeGenerator.Generate (coloured parts + per-corner crystal line).");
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

        private ShapeId Detour(Func<RandomResearchShapeGenerator, int, ShapeId> orig, RandomResearchShapeGenerator self,
            int level)
        {
            if (_isDisabled) return orig(self, level);

            var mode = GeneratorInternals.GetMode(self);
            if (mode?.Scenario == null || mode.Scenario.UniqueId.Id != UnsignedDirectiveMod.ScenarioId)
                return orig(self, level);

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
