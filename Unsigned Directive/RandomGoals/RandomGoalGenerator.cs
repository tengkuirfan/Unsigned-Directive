using System;
using System.Collections.Generic;
using Core.Randomizing;
using Game.Core.Map.Generation;
using Game.Core.Mode;
using Unity.Mathematics;

namespace UnsignedDirective.RandomGoals
{
    /// <summary>
    /// Unsigned Directive's version of RandomResearchShapeGenerator.Generate, for both random goal lines.
    /// </summary>
    /// <remarks>
    /// <b>Vanilla, crystal line:</b> base shape, crystallize (one colour), then repeatedly stack
    /// (+15% pin push above level 50) and 85% of the time crystallize again (one colour). One colour per
    /// pass, and the 85% roll can miss, so vanilla goals can still end with gaps and pins.
    /// <para>
    /// <b>Unsigned Directive, crystal line:</b> 1 base layer + n additional layers,
    /// n = clamp(level / 10, 0, MaxShapeLayers - 1). Each layer is one generated map-shape layer (gaps
    /// included); the 15% pin push above level 50 still applies. Layers are put on top of each other
    /// directly, without the stacker's gravity, so nothing falls into a gap below and the layer count is
    /// always 1 + n (a pin push can add one more; anything above MaxShapeLayers is cut off the top).
    /// Then <see cref="CrystalFlood"/> turns every gap and pin into a crystal, each a different colour
    /// within its layer, so the player has to mould and swap them together.
    /// </para>
    /// <para>
    /// <b>Base layers, both lines:</b> same generation types, weights, level gates and part counts as
    /// vanilla, but every non-crystal part picks its own colour from the whole scheme. Vanilla gives a
    /// layer one tier colour and leaves about half its parts (and 75% of crystal-line layers) uncoloured.
    /// The normal line is otherwise vanilla.
    /// </para>
    /// <para>
    /// Deterministic: it reuses the generator's own ConsistentRandom with the vanilla seed formula, so a
    /// given save + level always asks for the same shape. <b>Do not reorder rng calls</b> in this file,
    /// or existing saves will ask for different goals.
    /// </para>
    /// </remarks>
    internal static class RandomGoalGenerator
    {
        /// <summary>Level gates are cached up to this distance in vanilla's GenerationCache.</summary>
        private const int MaxCachedDistance = 50;

        public static ShapeId Generate(RandomResearchShapeGenerator self, GameMode mode, int level)
        {
            GeneratorState state = GeneratorInternals.Read(self);
            ConsistentRandom rng = state.Rng;
            string[] extraCodes = self.AdditionalShapeCodesPer10Levels ?? Array.Empty<string>();

            // same seed formula as vanilla (+117 on the crystal line)
            rng.SetSeed(mode.Seed + 333 * level + (self.Crystals ? 117 : 0) + extraCodes.Length * 993);

            int additionalLayers = math.clamp(level / 10, 0, mode.MaxShapeLayers - 1);

            ShapeId baseShape = GenerateBaseLayer(state.MapShapes, rng, level, state.Ids);
            if (baseShape.IsInvalid)
            {
                throw new InvalidOperationException($"map shape generator returned no shape for distance {level}");
            }

            GoalBuilder goal = self.Crystals
                ? new CrystalGoalBuilder(state, mode, baseShape)
                : new StackedGoalBuilder(state, baseShape);

            AddExtraShapeCodes(goal, extraCodes, mode, rng, level);

            for (int i = 0; i < additionalLayers; i++)
            {
                ShapeId layer = GenerateBaseLayer(state.MapShapes, rng, level, state.Ids);
                if (layer.IsInvalid)
                {
                    throw new InvalidOperationException($"map shape generator returned no stacked shape for distance {level}");
                }

                if (level > 50 && rng.TestPercentage(15))
                {
                    layer = state.PushPin.Execute(state.Shapes.GetDefinition(layer)).Result.Shape;
                }

                goal.AddShape(layer);
            }

            return goal.Finish();
        }

        /// <summary>
        /// RandomizedExtraShapesPer10Level, copied from vanilla. Empty in this scenario; kept so filling it in
        /// later behaves like it does in the base game.
        /// </summary>
        private static void AddExtraShapeCodes(GoalBuilder goal, string[] extraCodes, GameMode mode, ConsistentRandom rng, int level)
        {
            if (extraCodes.Length == 0)
            {
                return;
            }

            int partCount = mode.ShapesConfiguration.PartCount;
            int attempts = 1 + level / 7;
            bool placedAny = false;

            for (int i = 0; i < attempts; i++)
            {
                if (!rng.TestPercentage(25) && (placedAny || i != attempts - 1))
                {
                    continue;
                }

                int codeIndex = rng.Next(0, math.min(1 + level / 10, extraCodes.Length));
                string layerCode = "";
                bool placedPart = false;
                for (int j = 0; j < partCount; j++)
                {
                    if (rng.TestPercentage(25) || (!placedPart && j == partCount - 1))
                    {
                        layerCode += extraCodes[codeIndex];
                        placedPart = true;
                    }
                    else
                    {
                        layerCode += "--";
                    }
                }

                placedAny = true;
                goal.AddLayerCode(layerCode);
            }
        }

        #region Base layers

        /// <summary>
        /// MapShapeGenerator.GenerateClusterShape(rng, distance) with vanilla's generation types, weights, level
        /// gates and part counts. The only change is colour: every non-crystal part picks its own colour from
        /// all colours of the scheme.
        /// </summary>
        private static ShapeId GenerateBaseLayer(MapShapeGenerator generator, ConsistentRandom rng, int distanceToOrigin, IShapeIdManager ids)
        {
            MapShapeGeneratorState map = GeneratorInternals.Read(generator);

            MapShapeGenerationType[] types = map.GenerationCache[Math.Min(distanceToOrigin, MaxCachedDistance)];
            if (types.Length == 0)
            {
                return ShapeId.Invalid;
            }

            MapShapeGenerationType type = rng.Choice(types);
            List<IShapeColor> colors = SchemeColors.All(map.ColorScheme, "part");

            int partCount = map.ShapesConfig.PartCount;
            (int sameShapeParts, int randomShapeParts) = PartSplit(type, partCount);

            var parts = new List<ShapePart>(partCount);

            IShapeSubPart sameShape = PickRandomShape(map.ShapesConfig, map.Parameters, rng);
            for (int i = 0; i < sameShapeParts; i++)
            {
                parts.Add(new ShapePart(sameShape, rng.Choice(colors)));
            }

            for (int i = 0; i < randomShapeParts; i++)
            {
                IShapeSubPart shape = PickRandomShape(map.ShapesConfig, map.Parameters, rng);
                parts.Add(new ShapePart(shape, rng.Choice(colors)));
            }

            while (parts.Count < partCount)
            {
                parts.Add(ShapePart.Empty);
            }

            rng.Shuffle(parts);

            string hash = ShapeDefinition.ComputeHash(new[] { new ShapeLayer(parts.ToArray()) });
            return ids.Resolve(hash);
        }

        /// <summary>
        /// How many parts share one sub-part shape and how many get a random one, per generation type.
        /// The rest of the layer stays empty.
        /// </summary>
        private static (int SameShapeParts, int RandomShapeParts) PartSplit(MapShapeGenerationType type, int partCount)
        {
            switch (type)
            {
                case MapShapeGenerationType.UncoloredHalfShape:
                case MapShapeGenerationType.PrimaryColorHalfShape:
                case MapShapeGenerationType.SecondaryColorHalfShape:
                case MapShapeGenerationType.TertiaryColorHalfShape:
                    return (1, 1);

                case MapShapeGenerationType.UncoloredAlmostFullShape:
                case MapShapeGenerationType.PrimaryColorAlmostFullShape:
                case MapShapeGenerationType.SecondaryColorAlmostFullShape:
                case MapShapeGenerationType.TertiaryColorAlmostFullShape:
                    return (1, partCount / 2);

                case MapShapeGenerationType.UncoloredFullShape:
                case MapShapeGenerationType.PrimaryColorFullShape:
                case MapShapeGenerationType.SecondaryColorFullShape:
                case MapShapeGenerationType.TertiaryColorFullShape:
                    return (partCount / 2, partCount / 2);

                case MapShapeGenerationType.UncoloredFullShapePure:
                case MapShapeGenerationType.PrimaryColorFullShapePure:
                case MapShapeGenerationType.SecondaryColorFullShapePure:
                case MapShapeGenerationType.TertiaryColorFullShapePure:
                    return (partCount, 0);

                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "unknown map shape generation type");
            }
        }

        private static IShapeSubPart PickRandomShape(IShapesConfiguration config, MapGenerationParameters parameters, ConsistentRandom rng)
        {
            if (config.MapGenerationRareParts.Count > 0 && rng.TestPercentage(parameters.ShapePatchRareShapeLikelinessPercent))
            {
                return rng.Choice(config.MapGenerationRareParts);
            }
            if (config.MapGenerationVeryRareParts.Count > 0 && rng.TestPercentage(parameters.ShapePatchVeryRareShapeLikelinessPercent))
            {
                return rng.Choice(config.MapGenerationVeryRareParts);
            }
            return rng.Choice(config.MapGenerationCommonParts);
        }

        #endregion

        #region Goal builders

        /// <summary>
        /// Collects the layers of a goal. The two random lines combine layers differently.
        /// </summary>
        private abstract class GoalBuilder
        {
            /// <summary>Put a generated shape (one or more layers) on top.</summary>
            public abstract void AddShape(ShapeId shape);

            /// <summary>Put a single layer, given as a shape code like "Cu------", on top.</summary>
            public abstract void AddLayerCode(string layerCode);

            public abstract ShapeId Finish();
        }

        /// <summary>
        /// Normal line: vanilla behaviour, every layer goes through the stacker (with gravity).
        /// </summary>
        private sealed class StackedGoalBuilder : GoalBuilder
        {
            private readonly GeneratorState _state;
            private ShapeId _shape;

            public StackedGoalBuilder(GeneratorState state, ShapeId baseShape)
            {
                _state = state;
                _shape = baseShape;
            }

            public override void AddShape(ShapeId shape)
            {
                var payload = new ShapeOperationStackPayload(_state.Shapes.GetDefinition(_shape), _state.Shapes.GetDefinition(shape));
                _shape = _state.Stack.Execute(payload).Result.Shape;
            }

            public override void AddLayerCode(string layerCode)
            {
                AddShape(_state.Ids.Resolve(layerCode));
            }

            public override ShapeId Finish()
            {
                return _shape;
            }
        }

        /// <summary>
        /// Crystal line: layers go straight on top, no gravity (a pin-pushed shape brings its pin layer along),
        /// capped at MaxShapeLayers, then flooded with crystals.
        /// </summary>
        private sealed class CrystalGoalBuilder : GoalBuilder
        {
            private readonly GeneratorState _state;
            private readonly GameMode _mode;
            private readonly List<string> _layerCodes = new();

            public CrystalGoalBuilder(GeneratorState state, GameMode mode, ShapeId baseShape)
            {
                _state = state;
                _mode = mode;
                AddShape(baseShape);
            }

            public override void AddShape(ShapeId shape)
            {
                _layerCodes.AddRange(_state.Ids.IdToHash(shape).Split(':'));
            }

            public override void AddLayerCode(string layerCode)
            {
                _layerCodes.Add(layerCode);
            }

            public override ShapeId Finish()
            {
                // never taller than the scenario allows; extra layers come off the top
                int maxLayers = _mode.MaxShapeLayers;
                if (_layerCodes.Count > maxLayers)
                {
                    _layerCodes.RemoveRange(maxLayers, _layerCodes.Count - maxLayers);
                }

                ShapeId shape = _state.Ids.Resolve(string.Join(":", _layerCodes));
                return CrystalFlood.Apply(shape, _mode, _state.Rng, _state.Ids, _state.Crystallize);
            }
        }

        #endregion
    }
}
