using Microsoft.Xna.Framework;

namespace SaS1IndicatorsColorChanger
{
    /// <summary>
    ///     Legacy palette. Kept so old enum config values are migrated to RGBA strings.
    /// </summary>
    internal static class IndicatorPalette
    {
        private static readonly Vector3[] Colors =
        [
            new(0.45f, 0.45f, 0.45f),
            new(1f, 1f, 1f),
            new(1f, 0.85f, 0.3f),
            new(1f, 1f, 0.3f),
            new(1f, 0.35f, 0.35f),
            new(0.4f, 1f, 1f),
            new(0.4f, 1f, 0.4f),
            new(1f, 0.4f, 1f),
            new(0.4f, 0.55f, 1f)
        ];

        internal static Vector3 Get(IndicatorColor color)
        {
            var index = (int)color;
            if (index < 0 || index >= Colors.Length)
                index = 0;

            return Colors[index];
        }
    }
}
