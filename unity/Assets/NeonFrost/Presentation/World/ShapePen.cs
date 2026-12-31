using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Zeichnet Linien, Bögen und Scheiben aus einem gestreckten weißen Punkt. Der Rand liegt genau auf dem genannten Maß;
    /// ein zusätzlicher Lichtsaum hält Ansagen auch im Dunkeln lesbar.
    /// </summary>
    internal sealed class ShapePen
    {
        // Bögen bestehen aus so langen geraden Stücken; kürzer sieht niemand, länger wirkt eckig.
        private const float ArcStepPx = 12f;

        // Der Lichtsaum ist um so viel breiter als die Linie und deckt nur schwach.
        private const float HaloWidthFactor = 4f;
        private const float HaloLengthFactor = 1.35f;
        private const float HaloStrength = 0.55f;

        private readonly SpriteRef _dot;
        private readonly SpriteRef _halo;

        public ShapePen(SpriteCatalog sprites)
        {
            _dot = sprites.Find("fx/spark_2");
            _halo = sprites.Find("fx/light_radial");
        }

        /// <summary>Schicht, in die der Stift malt.</summary>
        public SpriteLayer Layer { get; set; } = SpriteLayer.GroundMark;

        /// <summary>Wahr: mit Lichtsaum.</summary>
        public bool Glows { get; set; }

        public void Line(ViewCanvas canvas, Vec2 from, Vec2 to, float width, Rgba color)
        {
            Vec2 way = to - from;
            float length = way.Length;
            if (length < 0.01f || color.A == 0)
            {
                return;
            }

            Vec2 center = from + way * 0.5f;
            float angle = way.Angle;
            canvas.Add(new SpriteDraw(_dot, center, new Vec2(length, width), Layer) { Rotation = angle, Color = color });
            if (Glows)
            {
                var size = new Vec2(length * HaloLengthFactor + width, width * HaloWidthFactor);
                canvas.Add(new SpriteDraw(_halo, center, size, Layer) { Rotation = angle, Color = color.Faded(HaloStrength) });
            }
        }

        /// <summary>Strichlinie; bis zum Anteil filled in der hellen, danach in der dunklen Farbe.</summary>
        public void Dashes(ViewCanvas canvas, Vec2 from, Vec2 to, float dashPx, float width, float filled, Rgba bright, Rgba dark)
        {
            Vec2 way = to - from;
            float length = way.Length;
            if (length < 0.01f)
            {
                return;
            }

            Vec2 unit = way / length;
            for (float at = 0f; at < length; at += dashPx * 1.5f)
            {
                Vec2 end = from + unit * MathF.Min(length, at + dashPx);
                Line(canvas, from + unit * at, end, width, at <= length * filled ? bright : dark);
            }
        }

        /// <summary>Bogen um center; Winkel im Bogenmaß.</summary>
        public void Arc(ViewCanvas canvas, Vec2 center, float radius, float fromAngle, float toAngle, float width, Rgba color)
        {
            float span = toAngle - fromAngle;
            int steps = Math.Max(2, (int)MathF.Ceiling(MathF.Abs(span) * radius / ArcStepPx));
            Vec2 last = center + Vec2.FromAngle(fromAngle, radius);
            for (int i = 1; i <= steps; i++)
            {
                Vec2 next = center + Vec2.FromAngle(fromAngle + span * i / steps, radius);
                Line(canvas, last, next, width, color);
                last = next;
            }
        }

        public void Circle(ViewCanvas canvas, Vec2 center, float radius, float width, Rgba color)
        {
            Arc(canvas, center, radius, 0f, MathUtil.TwoPi, width, color);
        }

        /// <summary>Gefüllte Scheibe aus waagerechten Streifen; sie bleibt immer innerhalb des Radius.</summary>
        public void Disc(ViewCanvas canvas, Vec2 center, float radius, Rgba color)
        {
            float strip = MathF.Max(3f, radius / 14f);
            for (float y = -radius; y < radius; y += strip)
            {
                float height = MathF.Min(strip, radius - y);
                float far = MathF.Max(MathF.Abs(y), MathF.Abs(y + height));
                float half = MathF.Sqrt(MathF.Max(0f, radius * radius - far * far));
                if (half > 0.5f)
                {
                    canvas.Add(new SpriteDraw(_dot, center + new Vec2(0f, y + height * 0.5f), new Vec2(half * 2f, height), Layer)
                    {
                        Color = color
                    });
                }
            }
        }
    }
}
