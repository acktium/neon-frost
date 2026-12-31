using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Lässt Blüten, Samen oder Blätter dicht über dem Boden mit dem Wind treiben: wenige, immer unter Figuren und Dingen,
    /// nie in Häusern. Im Winter gibt es keine.
    /// </summary>
    internal sealed class LeafPainter
    {
        private const int Variants = 3;
        private const float Jitter = 0.45f;
        private const float SwaysPerSecond = 1.1f;
        private const float Opacity = 0.85f;

        // Auch ohne Wind steht kein Blatt still in der Luft.
        private const float StillWind = 0.12f;

        private readonly SceneSeasons _tuning;
        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef[] _leaves = new SpriteRef[Variants];
        private FloorState _floor;
        private float _drift;

        public LeafPainter(SceneSeasons tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _sprites = sprites;
        }

        public void Update(FloorState floor, float deltaSeconds)
        {
            if (floor != _floor)
            {
                _floor = floor;
                for (int i = 0; i < Variants && floor.Season != Season.Winter; i++)
                {
                    _leaves[i] = _sprites.Find("season/" + floor.Season.ToString().ToLowerInvariant() + "/fx/leaf_" + i);
                }
            }

            _drift += MathF.Max(StillWind, floor.Weather.Wind) * _tuning.LeafPxPerSecond * deltaSeconds;
        }

        public void Paint(PaintScene scene)
        {
            float amount = scene.Floor.Weather.Leaves;
            if (amount <= 0.01f || scene.Floor.Season == Season.Winter)
            {
                return;
            }

            var reach = new Vec2(_tuning.LeafSwayPx * 2f, _tuning.LeafSwayPx * 2f);
            for (var cell = new DriftCells(scene.Seen, reach, _tuning.LeafCellPx, _drift, Jitter); cell.IsInside; cell.Next())
            {
                float turn = scene.Time * SwaysPerSecond + cell.Mixed % 63u;
                Vec2 at = cell.Center + new Vec2(0f, MathF.Sin(turn) * _tuning.LeafSwayPx);
                if (cell.Roll >= amount || scene.Floor.IsInside(at))
                {
                    continue;
                }

                SpriteRef sprite = _leaves[(int)(cell.Mixed >> 24) % Variants];
                scene.Canvas.Add(new SpriteDraw(sprite, at, _sprites.SizeOf(sprite), SpriteLayer.Decal)
                {
                    Rotation = MathF.Sin(turn * 0.7f) * 1.2f, Color = Rgba.White.Faded(Opacity)
                });
            }
        }
    }
}
