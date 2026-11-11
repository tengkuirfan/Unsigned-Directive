using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Randomizing;
using Game.Core.Map.Generation;
using Game.Core.Mode;

namespace UnsignedDirective.RandomGoals
{
    /// <summary>
    /// Reflection access to the private members of the vanilla random goal generator that
    /// <see cref="RandomGoalGenerator"/> needs. Everything game-internal is looked up here and only here,
    /// so a game update that renames something breaks one file, and <see cref="MissingMembers"/> reports
    /// exactly what changed instead of the hook throwing mid-game.
    /// </summary>
    internal static class GeneratorInternals
    {
        private const BindingFlags InstanceAny = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // must be declared before the fields below: static initializers run in textual order
        private static readonly List<string> Missing = new();

        // RandomResearchShapeGenerator
        public static readonly MethodInfo? GenerateMethod = typeof(RandomResearchShapeGenerator)
            .GetMethod("Generate", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(int) }, null);

        private static readonly FieldInfo ModeField = Required<RandomResearchShapeGenerator>("Mode");
        private static readonly FieldInfo RngField = Required<RandomResearchShapeGenerator>("Rng");
        private static readonly FieldInfo ShapesField = Required<RandomResearchShapeGenerator>("Shapes");
        private static readonly FieldInfo ShapeIdManagerField = Required<RandomResearchShapeGenerator>("ShapeIdManager");
        private static readonly FieldInfo MapShapeGeneratorField = Required<RandomResearchShapeGenerator>("MapShapeGenerator");
        private static readonly FieldInfo StackField = Required<RandomResearchShapeGenerator>("ShapeOperationStack");
        private static readonly FieldInfo PushPinField = Required<RandomResearchShapeGenerator>("ShapeOperationPushPin");
        private static readonly FieldInfo CrystallizeField = Required<RandomResearchShapeGenerator>("ShapeOperationCrystallize");

        // MapShapeGenerator
        private static readonly FieldInfo MapParametersField = Required<MapShapeGenerator>("MapGenerationParameters");
        private static readonly FieldInfo MapShapesConfigField = Required<MapShapeGenerator>("ShapesConfiguration");
        private static readonly FieldInfo MapColorSchemeField = Required<MapShapeGenerator>("ColorScheme");
        private static readonly FieldInfo MapGenerationCacheField = Required<MapShapeGenerator>("GenerationCache");

        // ShapeOperationCrystallize knows which sub-part codes mean "crystal" and "pin".
        // optional: CrystalFlood falls back to 'c' / 'P' if these ever disappear.
        private static readonly FieldInfo? CrystalPartField = typeof(ShapeOperationCrystallize).GetField("CrystalShapePart", InstanceAny);
        private static readonly FieldInfo? PinPartField = typeof(ShapeOperationCrystallize).GetField("PinShapePart", InstanceAny);

        /// <summary>
        /// Comma-separated list of members that could not be found, or null if everything is there.
        /// </summary>
        public static string? MissingMembers()
        {
            var missing = new List<string>(Missing);
            if (GenerateMethod == null)
            {
                missing.Add($"{nameof(RandomResearchShapeGenerator)}.Generate(int)");
            }
            return missing.Count == 0 ? null : string.Join(", ", missing);
        }

        public static GameMode? GetMode(RandomResearchShapeGenerator generator)
        {
            return ModeField.GetValue(generator) as GameMode;
        }

        public static GeneratorState Read(RandomResearchShapeGenerator generator)
        {
            return new GeneratorState(
                (ConsistentRandom)RngField.GetValue(generator),
                (IShapeRegistry)ShapesField.GetValue(generator),
                (IShapeIdManager)ShapeIdManagerField.GetValue(generator),
                (MapShapeGenerator)MapShapeGeneratorField.GetValue(generator),
                (ShapeOperationStack)StackField.GetValue(generator),
                (ShapeOperationPushPin)PushPinField.GetValue(generator),
                (ShapeOperationCrystallize)CrystallizeField.GetValue(generator));
        }

        public static MapShapeGeneratorState Read(MapShapeGenerator generator)
        {
            return new MapShapeGeneratorState(
                (MapGenerationParameters)MapParametersField.GetValue(generator),
                (IShapesConfiguration)MapShapesConfigField.GetValue(generator),
                (IShapeColorScheme)MapColorSchemeField.GetValue(generator),
                (Dictionary<int, MapShapeGenerationType[]>)MapGenerationCacheField.GetValue(generator));
        }

        public static char CrystalCode(ShapeOperationCrystallize crystallize)
        {
            return (CrystalPartField?.GetValue(crystallize) as IShapeSubPart)?.Code ?? 'c';
        }

        public static char PinCode(ShapeOperationCrystallize crystallize)
        {
            return (PinPartField?.GetValue(crystallize) as IShapeSubPart)?.Code ?? 'P';
        }

        private static FieldInfo Required<TOwner>(string name)
        {
            FieldInfo? field = typeof(TOwner).GetField(name, InstanceAny);
            if (field == null)
            {
                Missing.Add($"{typeof(TOwner).Name}.{name}");
            }
            return field!;
        }
    }

    /// <summary>The private state of one <see cref="RandomResearchShapeGenerator"/>.</summary>
    internal readonly struct GeneratorState
    {
        public readonly ConsistentRandom Rng;
        public readonly IShapeRegistry Shapes;
        public readonly IShapeIdManager Ids;
        public readonly MapShapeGenerator MapShapes;
        public readonly ShapeOperationStack Stack;
        public readonly ShapeOperationPushPin PushPin;
        public readonly ShapeOperationCrystallize Crystallize;

        public GeneratorState(
            ConsistentRandom rng,
            IShapeRegistry shapes,
            IShapeIdManager ids,
            MapShapeGenerator mapShapes,
            ShapeOperationStack stack,
            ShapeOperationPushPin pushPin,
            ShapeOperationCrystallize crystallize)
        {
            Rng = rng;
            Shapes = shapes;
            Ids = ids;
            MapShapes = mapShapes;
            Stack = stack;
            PushPin = pushPin;
            Crystallize = crystallize;
        }
    }

    /// <summary>The private state of one <see cref="MapShapeGenerator"/>.</summary>
    internal readonly struct MapShapeGeneratorState
    {
        public readonly MapGenerationParameters Parameters;
        public readonly IShapesConfiguration ShapesConfig;
        public readonly IShapeColorScheme ColorScheme;
        public readonly Dictionary<int, MapShapeGenerationType[]> GenerationCache;

        public MapShapeGeneratorState(
            MapGenerationParameters parameters,
            IShapesConfiguration shapesConfig,
            IShapeColorScheme colorScheme,
            Dictionary<int, MapShapeGenerationType[]> generationCache)
        {
            Parameters = parameters;
            ShapesConfig = shapesConfig;
            ColorScheme = colorScheme;
            GenerationCache = generationCache;
        }
    }
}
