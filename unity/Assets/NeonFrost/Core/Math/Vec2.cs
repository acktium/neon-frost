using System;
using System.Globalization;

namespace NeonFrost.Core.Math
{
    /// <summary>Unveränderlicher Vektor in Weltpixeln; y wächst nach unten, positive Winkel drehen am Bild im Uhrzeigersinn.</summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2 Zero => new Vec2(0f, 0f);
        public static Vec2 One => new Vec2(1f, 1f);
        public static Vec2 Right => new Vec2(1f, 0f);
        public static Vec2 Down => new Vec2(0f, 1f);

        public float LengthSquared => X * X + Y * Y;
        public float Length => MathF.Sqrt(LengthSquared);

        /// <summary>Einheitsvektor gleicher Richtung; der Nullvektor bleibt Null.</summary>
        public Vec2 Normalized
        {
            get
            {
                float length = Length;
                return length > 0f ? new Vec2(X / length, Y / length) : Zero;
            }
        }

        /// <summary>Richtung in Bogenmaß: 0 ist rechts, Pi/2 ist unten.</summary>
        public float Angle => MathF.Atan2(Y, X);

        /// <summary>Senkrechte: um 90 Grad im Uhrzeigersinn (am Bild) gedreht.</summary>
        public Vec2 Perpendicular => new Vec2(-Y, X);

        public static Vec2 FromAngle(float radians, float length = 1f)
        {
            return new Vec2(MathF.Cos(radians) * length, MathF.Sin(radians) * length);
        }

        public static float Dot(Vec2 a, Vec2 b)
        {
            return a.X * b.X + a.Y * b.Y;
        }

        /// <summary>Kreuzprodukt: positiv, wenn b am Bild im Uhrzeigersinn von a liegt.</summary>
        public static float Cross(Vec2 a, Vec2 b)
        {
            return a.X * b.Y - a.Y * b.X;
        }

        public static float Distance(Vec2 a, Vec2 b)
        {
            return (b - a).Length;
        }

        public static float DistanceSquared(Vec2 a, Vec2 b)
        {
            return (b - a).LengthSquared;
        }

        /// <summary>Mischt a und b; t wird nicht begrenzt.</summary>
        public static Vec2 Lerp(Vec2 a, Vec2 b, float t)
        {
            return a + (b - a) * t;
        }

        public Vec2 Rotate(float radians)
        {
            float cos = MathF.Cos(radians);
            float sin = MathF.Sin(radians);
            return new Vec2(X * cos - Y * sin, X * sin + Y * cos);
        }

        /// <summary>Kürzt den Vektor auf höchstens maxLength.</summary>
        public Vec2 ClampLength(float maxLength)
        {
            return LengthSquared > maxLength * maxLength ? Normalized * maxLength : this;
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 a) => new Vec2(-a.X, -a.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
        public static Vec2 operator *(float s, Vec2 a) => new Vec2(a.X * s, a.Y * s);
        public static Vec2 operator /(Vec2 a, float s) => new Vec2(a.X / s, a.Y / s);
        public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);
        public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);

        public bool Equals(Vec2 other)
        {
            return X.Equals(other.X) && Y.Equals(other.Y);
        }

        public override bool Equals(object obj)
        {
            return obj is Vec2 other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:0.###}; {1:0.###})", X, Y);
        }
    }
}
