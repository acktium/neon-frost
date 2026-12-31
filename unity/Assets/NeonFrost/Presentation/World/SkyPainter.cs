using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt Nebelschwaden und Wolkenschatten. Beide hängen an der Welt und ziehen mit dem Wind; ein fester Wurf je Rasterfeld
    /// gibt jeder Schwade ihren Ort und ihre Dichte. Nebel leuchtet im Umgebungslicht, Wolken verdunkeln.
    /// </summary>
    internal sealed class SkyPainter
    {
        // Der weiche Schattenfleck ist in der Mitte nur halb gedeckt.
        private const float ShadowPeak = 0.5f;

        private readonly SceneSky _tuning;
        private readonly SpriteRef _glow;
        private readonly SpriteRef _shadow;
        private float _drift;

        public SkyPainter(SceneSky tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _glow = sprites.Find("fx/light_radial");
            _shadow = sprites.Find("fx/shadow");
        }

        public void Update(float wind, float deltaSeconds)
        {
            _drift += wind * _tuning.DriftPxPerSecond * deltaSeconds;
        }

        public void Paint(PaintScene scene, ViewPlan view)
        {
            PaintClouds(scene, view.Weather.Clouds);
            PaintFog(scene, view.Weather.Fog, view.Ambient);
        }

        private void PaintClouds(PaintScene scene, float clouds)
        {
            if (clouds <= 0.01f)
            {
                return;
            }

            var size = new Vec2(_tuning.CloudCellPx * _tuning.CloudWidthPerCell, _tuning.CloudCellPx * _tuning.CloudHeightPerCell);
            for (Cell cell = Start(scene, _tuning.CloudCellPx, size); cell.IsInside; cell.Next())
            {
                float strength = clouds * _tuning.CloudDarkness / ShadowPeak * cell.Roll;
                scene.Canvas.Add(new SpriteDraw(_shadow, cell.Center, size, SpriteLayer.Weather) { Color = Rgba.White.Faded(strength) });
            }
        }

        private void PaintFog(PaintScene scene, float fog, Rgba ambient)
        {
            if (fog <= 0.01f)
            {
                return;
            }

            ColorRgb accent = scene.Floor.Def.AccentColor;
            Rgba color = Rgba.Lerp(ambient, new Rgba(accent.R, accent.G, accent.B), 0.15f);
            var size = new Vec2(_tuning.FogCellPx * _tuning.FogWidthPerCell, _tuning.FogCellPx * _tuning.FogHeightPerCell);
            for (Cell cell = Start(scene, _tuning.FogCellPx, size); cell.IsInside; cell.Next())
            {
                float strength = MathF.Min(_tuning.FogMax, fog * (_tuning.FogMin + _tuning.FogSpread * cell.Roll)) * _tuning.FogGlow;
                scene.Canvas.Add(new SpriteDraw(_glow, cell.Center, size, SpriteLayer.Weather) { Color = color.Faded(strength) });
            }
        }

        private Cell Start(PaintScene scene, float side, Vec2 size)
        {
            RectF seen = scene.Seen;
            float marginX = size.X * 0.5f;
            float marginY = size.Y * 0.5f;
            var area = new RectF(seen.X - marginX, seen.Y - marginY, seen.Width + size.X, seen.Height + size.Y);
            return new Cell(area, side, _drift, _tuning.JitterShare);
        }

        /// <summary>Läuft zeilenweise über alle Rasterfelder, deren Fleck das Bild berühren kann.</summary>
        private struct Cell
        {
            private readonly RectF _area;
            private readonly float _side;
            private readonly float _drift;
            private readonly float _jitter;
            private readonly int _left;
            private readonly int _right;
            private readonly int _bottom;
            private int _x;
            private int _y;

            public Cell(RectF area, float side, float drift, float jitter)
            {
                _area = area;
                _side = side;
                _drift = drift;
                _jitter = jitter;
                _left = (int)MathF.Floor((area.Left - drift) / side) - 1;
                _right = (int)MathF.Ceiling((area.Right - drift) / side) + 1;
                _bottom = (int)MathF.Ceiling(area.Bottom / side) + 1;
                _x = _left;
                _y = (int)MathF.Floor(area.Top / side) - 1;
                Center = Vec2.Zero;
                Roll = 0f;
                Place();
                if (!_area.Contains(Center))
                {
                    Next();
                }
            }

            public Vec2 Center { get; private set; }

            /// <summary>Fester Wurf 0 bis 1 dieses Felds.</summary>
            public float Roll { get; private set; }

            public bool IsInside => _y <= _bottom;

            public void Next()
            {
                do
                {
                    _x++;
                    if (_x > _right)
                    {
                        _x = _left;
                        _y++;
                    }

                    Place();
                }
                while (IsInside && !_area.Contains(Center));
            }

            private void Place()
            {
                uint mixed = TileSet.Mix(_x + 4099, _y + 911);
                Roll = (mixed & 255u) / 255f;
                float offsetX = ((mixed >> 8 & 255u) / 255f - 0.5f) * 2f * _jitter;
                float offsetY = ((mixed >> 16 & 255u) / 255f - 0.5f) * 2f * _jitter;
                Center = new Vec2((_x + 0.5f + offsetX) * _side + _drift, (_y + 0.5f + offsetY) * _side);
            }
        }
    }
}
