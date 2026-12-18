using System;
using System.Collections.Generic;
using Core.Randomizing;
using Game.Core.Map.Generation;
using Game.Core.Mode;
using Unity.Mathematics;

namespace UnsignedDirective.RandomGoals
{
    internal static class RandomGoalGenerator
    {
        private const int MaxCachedDistance = 50;

        /// ROS0 parts: one of these or a pin, picked uniformly. Repeat a letter to weight it.
        private static readonly char[] SolidCodes = { 'H', 'G', 'F' };

        private const string EmptyPart = "--";
        private const char PinColor = '-';

        public static ShapeId Generate(RandomResearchShapeGenerator self, GameMode mode, int level)
        {
            var state = GeneratorInternals.Read(self);
            var rng = state.Rng;
            var extraCodes = self.AdditionalShapeCodesPer10Levels ?? Array.Empty<string>();

            rng.SetSeed(mode.Seed + 333 * level + (self.Crystals ? 117 : 0) + extraCodes.Length * 993);

            var layerCount = 1 + math.clamp(level / 10, 0, mode.MaxShapeLayers - 1);

            return self.Crystals
                ? CornerColumns.Generate(state, mode, layerCount)
                : GenerateStacked(state, mode, extraCodes, level, layerCount);
        }

        #region Normal line

        private static ShapeId GenerateStacked(GeneratorState state, GameMode mode, string[] extraCodes, int level,
            int layerCount)
        {
            var rng = state.Rng;

            var pinCode = GeneratorInternals.PinCode(state.Crystallize);
            var subParts = new char[SolidCodes.Length + 1];
            SolidCodes.CopyTo(subParts, 0);
            subParts[SolidCodes.Length] = pinCode;

            var goal = GenerateBaseLayer(state, subParts, pinCode, level);
            if (goal.IsInvalid)
                throw new InvalidOperationException($"map shape generator returned no shape for distance {level}");

            goal = AddExtraShapeCodes(state, goal, extraCodes, mode, rng, level);

            for (var i = 1; i < layerCount; i++)
            {
                var layer = GenerateBaseLayer(state, subParts, pinCode, level);
                if (layer.IsInvalid)
                    throw new InvalidOperationException($"map shape generator returned no stacked shape for distance {level}");

                goal = Stack(state, goal, layer);
            }

            return goal;
        }

        private static ShapeId Stack(GeneratorState state, ShapeId bottom, ShapeId top)
        {
            var payload =
                new ShapeOperationStackPayload(state.Shapes.GetDefinition(bottom), state.Shapes.GetDefinition(top));
            return state.Stack.Execute(payload).Result.Shape;
        }

        /// RandomizedExtraShapesPer10Level, copied from vanilla. Empty in this scenario; kept so filling it in
        /// later behaves like it does in the base game. Normal line only.
        private static ShapeId AddExtraShapeCodes(GeneratorState state, ShapeId goal, string[] extraCodes,
            GameMode mode, ConsistentRandom rng, int level)
        {
            if (extraCodes.Length == 0) return goal;

            var partCount = mode.ShapesConfiguration.PartCount;
            var attempts = 1 + level / 7;
            var placedAny = false;

            for (var i = 0; i < attempts; i++)
            {
                if (!rng.TestPercentage(25) && (placedAny || i != attempts - 1)) continue;

                var codeIndex = rng.Next(0, math.min(1 + level / 10, extraCodes.Length));
                var layerCode = "";
                var placedPart = false;
                for (var j = 0; j < partCount; j++)
                {
                    if (rng.TestPercentage(25) || (!placedPart && j == partCount - 1))
                    {
                        layerCode += extraCodes[codeIndex];
                        placedPart = true;
                    }
                    else layerCode += EmptyPart;
                }

                placedAny = true;
                goal = Stack(state, goal, state.Ids.Resolve(layerCode));
            }

            return goal;
        }

        #endregion

        #region Base layers

        /// One ROS0 layer. Vanilla's generation types, weights, level gates and part counts decide how many parts
        /// are filled; each filled part is H / G / F / pin, and every non-pin part gets its own colour from the
        /// whole scheme. Pins are colourless. Gravity is left to the stacker.
        private static ShapeId GenerateBaseLayer(GeneratorState state, char[] subParts, char pinCode,
            int distanceToOrigin)
        {
            var rng = state.Rng;
            var map = GeneratorInternals.Read(state.MapShapes);

            var types = map.GenerationCache[Math.Min(distanceToOrigin, MaxCachedDistance)];
            if (types.Length == 0) return ShapeId.Invalid;

            var type = rng.Choice(types);
            var colors = SchemeColors.All(map.ColorScheme, "part");

            var partCount = map.ShapesConfig.PartCount;
            var (sameShapeParts, randomShapeParts) = PartSplit(type, partCount);

            var parts = new List<string>(partCount);

            var sameShape = rng.Choice(subParts);
            for (var i = 0; i < sameShapeParts; i++) parts.Add(Part(sameShape, pinCode, colors, rng));
            for (var i = 0; i < randomShapeParts; i++) parts.Add(Part(rng.Choice(subParts), pinCode, colors, rng));
            while (parts.Count < partCount) parts.Add(EmptyPart);

            rng.Shuffle(parts);

            return state.Ids.Resolve(string.Concat(parts));
        }
        
        private static string Part(char subPart, char pinCode, List<IShapeColor> colors, ConsistentRandom rng)
        {
            var color = subPart == pinCode ? PinColor : rng.Choice(colors).Code;
            return $"{subPart}{color}";
        }
        
        private static (int SameShapeParts, int RandomShapeParts) PartSplit(MapShapeGenerationType type, int partCount)
        {
            return type switch
            {
                MapShapeGenerationType.UncoloredHalfShape or MapShapeGenerationType.PrimaryColorHalfShape
                    or MapShapeGenerationType.SecondaryColorHalfShape
                    or MapShapeGenerationType.TertiaryColorHalfShape => (1, 1),
                MapShapeGenerationType.UncoloredAlmostFullShape or MapShapeGenerationType.PrimaryColorAlmostFullShape
                    or MapShapeGenerationType.SecondaryColorAlmostFullShape
                    or MapShapeGenerationType.TertiaryColorAlmostFullShape => (1, partCount / 2),
                MapShapeGenerationType.UncoloredFullShape or MapShapeGenerationType.PrimaryColorFullShape
                    or MapShapeGenerationType.SecondaryColorFullShape
                    or MapShapeGenerationType.TertiaryColorFullShape => (partCount / 2, partCount / 2),
                MapShapeGenerationType.UncoloredFullShapePure or MapShapeGenerationType.PrimaryColorFullShapePure
                    or MapShapeGenerationType.SecondaryColorFullShapePure
                    or MapShapeGenerationType.TertiaryColorFullShapePure => (partCount, 0),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, "unknown map shape generation type")
            };
        }

        #endregion
    }
}
