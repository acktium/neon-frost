using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Läuft zeilenweise über ein Raster, das mit dem Wind zieht, und nennt je Feld einen festen Ort und Wurf: alle Felder,
    /// deren Fleck das Bild berühren kann.
    /// </summary>
    internal struct DriftCells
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

        /// <param name="seen">Sichtbarer Ausschnitt.</param>
        /// <param name="size">Größe eines Flecks.</param>
        /// <param name="jitter">So weit rückt ein Fleck höchstens aus seinem Raster, als Anteil des Abstands.</param>
        public DriftCells(RectF seen, Vec2 size, float side, float drift, float jitter)
        {
            _area = new RectF(seen.X - size.X * 0.5f, seen.Y - size.Y * 0.5f, seen.Width + size.X, seen.Height + size.Y);
            _side = side;
            _drift = drift;
            _jitter = jitter;
            _left = (int)MathF.Floor((_area.Left - drift) / side) - 1;
            _right = (int)MathF.Ceiling((_area.Right - drift) / side) + 1;
            _bottom = (int)MathF.Ceiling(_area.Bottom / side) + 1;
            _x = _left;
            _y = (int)MathF.Floor(_area.Top / side) - 1;
            Center = Vec2.Zero;
            Roll = 0f;
            Mixed = 0u;
            Place();
            if (!_area.Contains(Center))
            {
                Next();
            }
        }

        public Vec2 Center { get; private set; }

        /// <summary>Fester Wurf 0 bis 1 dieses Felds.</summary>
        public float Roll { get; private set; }

        /// <summary>Mischwert dieses Felds für weitere feste Würfe.</summary>
        public uint Mixed { get; private set; }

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
            Mixed = TileSet.Mix(_x + 4099, _y + 911);
            Roll = (Mixed & 255u) / 255f;
            float offsetX = ((Mixed >> 8 & 255u) / 255f - 0.5f) * 2f * _jitter;
            float offsetY = ((Mixed >> 16 & 255u) / 255f - 0.5f) * 2f * _jitter;
            Center = new Vec2((_x + 0.5f + offsetX) * _side + _drift, (_y + 0.5f + offsetY) * _side);
        }
    }
}
