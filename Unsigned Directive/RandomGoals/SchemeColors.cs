using System.Collections.Generic;
using Core.Randomizing;
using Game.Core.Map.Generation;
using Game.Core.Mode;

namespace UnsignedDirective.RandomGoals
{
    /// <summary>
    /// Every colour of a shape colour scheme, uncoloured included (r g b c m y w k u in RGBFlex).
    /// </summary>
    internal static class SchemeColors
    {
        private static readonly ModLogger Log = ModLogger.For("ros1");
        private static readonly HashSet<string> LoggedPurposes = new();

        /// <summary>
        /// The scheme's colours plus its default (uncoloured) colour, in scheme order.
        /// The first call per <paramref name="purpose"/> logs the resulting colour codes.
        /// </summary>
        public static List<IShapeColor> All(IShapeColorScheme scheme, string purpose)
        {
            var colors = new List<IShapeColor>(scheme.Colors);

            IShapeColor uncolored = scheme.DefaultShapeColor;
            if (uncolored != null && !colors.Contains(uncolored))
            {
                colors.Add(uncolored);
            }

            if (LoggedPurposes.Add(purpose))
            {
                var codes = new List<string>(colors.Count);
                foreach (IShapeColor color in colors)
                {
                    codes.Add(color.Code.ToString());
                }
                Log.Info($"{purpose} colours: {string.Join(" ", codes)}");
            }

            return colors;
        }
    }
}
