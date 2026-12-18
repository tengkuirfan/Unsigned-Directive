using System.Text;

namespace UnsignedDirective.RandomGoals
{
    internal static class CornerColumns
    {
        private const char LayerSeparator = ':';

        /// Non-crystal sub-parts a corner can use. The c code is added from the game at runtime.
        private static readonly char[] SolidCodes = { 'H', 'G', 'F' };

        public static ShapeId Generate(GeneratorState state, GameMode mode, int layerCount)
        {
            var rng = state.Rng;
            var cornerCount = mode.ShapesConfiguration.PartCount;

            var subParts = new char[SolidCodes.Length + 1];
            SolidCodes.CopyTo(subParts, 0);
            subParts[SolidCodes.Length] = GeneratorInternals.CrystalCode(state.Crystallize);

            var colors = SchemeColors.All(mode.ShapeColorScheme, "corner");

            var parts = new string[layerCount, cornerCount];
            for (var corner = 0; corner < cornerCount; corner++)
            {
                for (var layer = 0; layer < layerCount; layer++)
                {
                    var subPart = rng.Choice(subParts);
                    var color = rng.Choice(colors).Code;
                    parts[layer, corner] = $"{subPart}{color}";
                }
            }

            var code = new StringBuilder(layerCount * (cornerCount * 2 + 1));
            for (var layer = 0; layer < layerCount; layer++)
            {
                if (layer > 0) code.Append(LayerSeparator);
                for (var corner = 0; corner < cornerCount; corner++) code.Append(parts[layer, corner]);
            }

            return state.Ids.Resolve(code.ToString());
        }
    }
}
