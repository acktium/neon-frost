using System;
using System.Globalization;

namespace NeonFrost.Core.Math
{
    /// <summary>Unveränderliches achsparalleles Rechteck in Weltpixeln, beschrieben durch linke obere Ecke und Größe.</summary>
    public readonly struct RectF : IEquatable<RectF>
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Width;
        public readonly float Height;

        public RectF(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float Left => X;
        public float Top => Y;
        public float Right => X + Width;
        public float Bottom => Y + Height;
        public Vec2 Center => new Vec2(X + Width * 0.5f, Y + Height * 0.5f);
        public Vec2 Size => new Vec2(Width, Height);

        public static RectF FromCenter(Vec2 center, float width, float height)
        {
            return new RectF(center.X - width * 0.5f, center.Y - height * 0.5f, width, height);
        }

        /// <summary>Linke und obere Kante gehören dazu, rechte und untere nicht (Kacheln überlappen so nie).</summary>
        public bool Contains(Vec2 point)
        {
            return point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
        }

        /// <summary>Wahr nur bei echter Überschneidung; bloßes Berühren zählt nicht.</summary>
        public bool Overlaps(RectF other)
        {
            return Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
        }

        /// <summary>Wächst nach allen vier Seiten um amount (negativ: schrumpft).</summary>
        public RectF Inflate(float amount)
        {
            return new RectF(X - amount, Y - amount, Width + amount * 2f, Height + amount * 2f);
        }

        public Vec2 ClosestPoint(Vec2 point)
        {
            return new Vec2(MathUtil.Clamp(point.X, Left, Right), MathUtil.Clamp(point.Y, Top, Bottom));
        }

        public static bool operator ==(RectF a, RectF b) => a.Equals(b);
        public static bool operator !=(RectF a, RectF b) => !a.Equals(b);

        public bool Equals(RectF other)
        {
            return X.Equals(other.X) && Y.Equals(other.Y) && Width.Equals(other.Width) && Height.Equals(other.Height);
        }

        public override bool Equals(object obj)
        {
            return obj is RectF other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y, Width, Height);
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "[{0:0.##}; {1:0.##}; {2:0.##} x {3:0.##}]", X, Y, Width, Height);
        }
    }
}
