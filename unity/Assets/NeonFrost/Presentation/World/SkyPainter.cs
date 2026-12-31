using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt Wolkenschatten. Sie hängen an der Welt und ziehen mit dem Wind; ein fester Wurf je Rasterfeld gibt jedem seinen
    /// Ort und seine Tiefe. Nebel rechnet der Wettershader aus, weil er die Welt verdeckt statt sie aufzuhellen.
    /// </summary>
    internal sealed class SkyPainter
    {
        // Der weiche Schattenfleck ist in der Mitte nur halb gedeckt.
        private const float ShadowPeak = 0.5f;

        private readonly SceneSky _tuning;
        private readonly SpriteRef _shadow;
        private float _drift;

        public SkyPainter(SceneSky tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _shadow = sprites.Find("fx/shadow");
        }

        public void Update(float wind, float deltaSeconds)
        {
            _drift += wind * _tuning.DriftPxPerSecond * deltaSeconds;
        }

        public void Paint(PaintScene scene, ViewPlan view)
        {
            float clouds = view.Weather.Clouds;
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
