using System;
using System.Collections.Generic;
using Core.Randomizing;
using Game.Core.Map.Generation;
using Game.Core.Mode;

namespace UnsignedDirective.RandomGoals
{
    /// <summary>
    /// Turns every empty part and every pin of a shape into a crystal. Within a layer no two crystals share a
    /// colour; each layer draws from its own freshly shuffled pool of all scheme colours.
    /// </summary>
    /// <remarks>
    /// Different colours touching in one layer can't come out of a single crystal generator pass, which is
    /// what forces the Swapper. The result never contains "--" or "P-", so every part is supported.
    /// </remarks>
    internal static class CrystalFlood
    {
        private const char EmptyCode = '-';
        private const char LayerSeparator = ':';

        public static ShapeId Apply(ShapeId shape, GameMode mode, ConsistentRandom rng, IShapeIdManager ids, ShapeOperationCrystallize crystallize)
        {
            char crystalCode = GeneratorInternals.CrystalCode(crystallize);
            char pinCode = GeneratorInternals.PinCode(crystallize);
            List<IShapeColor> colors = SchemeColors.All(mode.ShapeColorScheme, "crystal");

            // shape code: "p0p1..:p0p1..", two chars (sub-part, colour) per part
            string[] layerCodes = ids.IdToHash(shape).Split(LayerSeparator);

            for (int i = 0; i < layerCodes.Length; i++)
            {
                char[] layer = layerCodes[i].ToCharArray();
                int partCount = layer.Length / 2;

                var pool = new List<IShapeColor>(colors);
                rng.Shuffle(pool);
                int next = 0;

                for (int p = 0; p < partCount; p++)
                {
                    char subPart = layer[2 * p];
                    if (subPart != EmptyCode && subPart != pinCode)
                    {
                        continue;
                    }

                    // only reachable with more parts per layer than the scheme has colours
                    if (next >= pool.Count)
                    {
                        throw new InvalidOperationException($"layer {i} needs more than {pool.Count} crystal colours");
                    }

                    layer[2 * p] = crystalCode;
                    layer[2 * p + 1] = pool[next++].Code;
                }

                layerCodes[i] = new string(layer);
            }

            return ids.Resolve(string.Join(LayerSeparator.ToString(), layerCodes));
        }
    }
}
