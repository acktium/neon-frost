using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt die großen, ruhigen Lichter der Straße: weite Lichtinseln in den Farben der Ebene, auf nassem Boden heller, und
    /// das Bodenbild am Wahrzeichen.
    /// </summary>
    internal sealed class StreetDecor
    {
        // Eines von so vielen Rasterfeldern trägt eine Insel; Form und Atem stammen aus der Vorlage.
        private const uint IslandEvery = 3;
        private const float BreathPerSecond = 0.45f;
        private const float BreathDepth = 0.18f;
        private static readonly Vec2 IslandSize = new Vec2(430f, 190f);

        private readonly SceneGround _tuning;
        private readonly SceneWetFloor _wet;
        private readonly SpriteRef _pool;
        private readonly SpriteRef _medallion;

        public StreetDecor(SceneTuning tuning, SpriteCatalog sprites)
        {
            _tuning = tuning.Ground;
            _wet = tuning.WetFloor;
            _pool = sprites.Find("fx/light_pool");
            _medallion = sprites.Find("fx/medallion");
        }

        public void Paint(PaintScene scene)
        {
            PaintLandmark(scene);
            PaintIslands(scene);
        }

        private void PaintLandmark(PaintScene scene)
        {
            FloorState floor = scene.Floor;
            Vec2 at = floor.Level.MainLandmark;
            var size = new Vec2(_tuning.LandmarkPx, _tuning.LandmarkPx);
            if (_tuning.LandmarkPx <= 0f || floor.IsInside(at) || !scene.Reach.Contains(at))
            {
                return;
            }

            ColorRgb color = floor.Def.LandmarkColor;
            scene.Canvas.Add(new SpriteDraw(_medallion, at, size, SpriteLayer.Decal)
            {
                Color = new Rgba(color.R, color.G, color.B).Faded(_tuning.LandmarkAlpha), Glow = _tuning.LaneGlow
            });
        }

        private void PaintIslands(PaintScene scene)
        {
            float side = _tuning.IslandCellPx;
            float strength = _tuning.IslandStrength + _tuning.IslandWetGain * WetFloor.WetnessOf(_wet, scene.Floor.Weather);
            int right = (int)MathF.Floor(scene.Reach.Right / side);
            int bottom = (int)MathF.Floor(scene.Reach.Bottom / side);
            for (int y = (int)MathF.Floor(scene.Reach.Top / side); y <= bottom; y++)
            {
                for (int x = (int)MathF.Floor(scene.Reach.Left / side); x <= right; x++)
                {
                    uint mixed = TileSet.Mix(x + 37, y + 71);
                    var at = new Vec2((x + (mixed >> 4 & 63u) / 64f) * side, (y + (mixed >> 11 & 63u) / 64f) * side);
                    if (mixed % IslandEvery != 0 || !scene.Reach.Contains(at) || scene.Floor.IsInside(at))
                    {
                        continue;
                    }

                    ColorRgb color = scene.Floor.Def.LaneColors[(int)(mixed >> 18 & 1u)];
                    float breath = 1f - BreathDepth + BreathDepth * MathF.Sin(scene.Time * BreathPerSecond + mixed % 17u);
                    scene.Canvas.Add(new SpriteDraw(_pool, at, IslandSize, SpriteLayer.Decal)
                    {
                        Color = new Rgba(color.R, color.G, color.B).Faded(strength * breath)
                    });
                }
            }
        }
    }
}
