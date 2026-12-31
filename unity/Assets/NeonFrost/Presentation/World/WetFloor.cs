using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt, was Lampen auf den Boden werfen: einen flachen Lichtfleck unter jeder und einen Streifen Spiegelung unter
    /// Schildern, Laternen und dem Weihnachtsbaum. Auf nassem Boden wird der Streifen länger und heller.
    /// </summary>
    internal sealed class WetFloor
    {
        private const float PoolBelowLightPx = 18f;
        private const float PoolWidthPerRadius = 1.1f;
        private const float PoolHeightPerRadius = 0.45f;
        private const float StreakBelowLightPx = 26f;
        private const float StreakWidthPx = 48f;
        private const float StreakHeightPx = 80f;

        private readonly SceneWetFloor _tuning;
        private readonly SpriteRef _pool;
        private readonly SpriteRef _streak;

        public WetFloor(SceneWetFloor tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _pool = sprites.Find("fx/light_pool");
            _streak = sprites.Find("fx/light_reflection");
        }

        /// <summary>Nässe 0 bis 1 aus Regen und Nebel.</summary>
        public static float WetnessOf(SceneWetFloor tuning, WeatherState weather)
        {
            return MathUtil.Clamp01(weather.Rain + tuning.FogWetness * weather.Fog);
        }

        /// <param name="kind">Art des Dings, zu dem das Licht gehört; leer ohne.</param>
        public void Paint(PaintScene scene, Vec2 light, float radius, Rgba color, float intensity, string kind)
        {
            WeatherState weather = scene.Floor.Weather;
            float strength = MathUtil.Clamp01(intensity);
            float pool = _tuning.PoolStrength * strength
                * (1f + _tuning.PoolFogGain * weather.Fog - _tuning.PoolSunLoss * weather.Sun);
            scene.Canvas.Add(new SpriteDraw(_pool, light + new Vec2(0f, PoolBelowLightPx),
                new Vec2(radius * PoolWidthPerRadius, radius * PoolHeightPerRadius), SpriteLayer.Decal)
            {
                Color = color.Faded(MathUtil.Clamp01(pool))
            });
            if (kind != "neon_sign" && kind != "streetlamp" && kind != "xmas_tree")
            {
                return;
            }

            float wet = WetnessOf(_tuning, weather);
            float streak = _tuning.StreakStrength * strength
                * (_tuning.StreakDry + _tuning.StreakWetGain * wet - _tuning.StreakSunLoss * weather.Sun);
            scene.Canvas.Add(new SpriteDraw(_streak, light + new Vec2(0f, StreakBelowLightPx),
                new Vec2(StreakWidthPx, StreakHeightPx * (0.7f + 0.55f * wet)), SpriteLayer.Decal)
            {
                Color = color.Faded(MathUtil.Clamp01(streak))
            });
        }
    }
}
