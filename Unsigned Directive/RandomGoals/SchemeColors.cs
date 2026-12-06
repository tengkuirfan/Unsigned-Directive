using System.Collections.Generic;
using System.Linq;

namespace UnsignedDirective.RandomGoals
{
    internal static class SchemeColors
    {
        private static readonly ModLogger Log = ModLogger.For("ros1");
        private static readonly HashSet<string> LoggedPurposes = new();

        public static List<IShapeColor> All(IShapeColorScheme scheme, string purpose)
        {
            var colors = new List<IShapeColor>(scheme.Colors);

            var uncolored = scheme.DefaultShapeColor;
            if (uncolored != null && !colors.Contains(uncolored)) colors.Add(uncolored);

            if (LoggedPurposes.Add(purpose))
                Log.Info($"{purpose} colours: {string.Join(" ", colors.Select(color => color.Code))}");

            return colors;
        }
    }
}
