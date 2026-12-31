using System;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>Hält eine Farbe mit vier Bytes (Rot, Grün, Blau, Deckkraft); 255 ist voll.</summary>
    public readonly struct Rgba : IEquatable<Rgba>
    {
        public readonly byte R;
        public readonly byte G;
        public readonly byte B;
        public readonly byte A;

        public Rgba(byte r, byte g, byte b, byte a = 255)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static Rgba White => new Rgba(255, 255, 255);
        public static Rgba Black => new Rgba(0, 0, 0);
        public static Rgba Clear => new Rgba(0, 0, 0, 0);

        /// <summary>Gleiche Farbe, deren Deckkraft mit factor (0..1) malgenommen ist.</summary>
        public Rgba Faded(float factor)
        {
            return new Rgba(R, G, B, ToByte(A * factor));
        }

        /// <summary>Mischt a und b; t wird auf 0..1 begrenzt.</summary>
        public static Rgba Lerp(Rgba a, Rgba b, float t)
        {
            float k = t < 0f ? 0f : t > 1f ? 1f : t;
            return new Rgba(Mix(a.R, b.R, k), Mix(a.G, b.G, k), Mix(a.B, b.B, k), Mix(a.A, b.A, k));
        }

        public static bool operator ==(Rgba a, Rgba b) => a.Equals(b);
        public static bool operator !=(Rgba a, Rgba b) => !a.Equals(b);

        public bool Equals(Rgba other)
        {
            return R == other.R && G == other.G && B == other.B && A == other.A;
        }

        public override bool Equals(object obj)
        {
            return obj is Rgba other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (R << 24) | (G << 16) | (B << 8) | A;
        }

        public override string ToString()
        {
            return "(" + R + ", " + G + ", " + B + ", " + A + ")";
        }

        private static byte Mix(byte a, byte b, float t)
        {
            return ToByte(a + (b - a) * t);
        }

        private static byte ToByte(float value)
        {
            return (byte)(value <= 0f ? 0f : value >= 255f ? 255f : MathF.Round(value));
        }
    }
}
