using System;

namespace NeonFrost.Core.Math
{
    /// <summary>Sammelt kleine Rechenhilfen für Zahlen und Winkel (Winkel immer in Bogenmaß).</summary>
    public static class MathUtil
    {
        /// <summary>Umrechnung von Grad ins Bogenmaß.</summary>
        public const float DegreesToRadians = Pi / 180f;

        public const float Pi = MathF.PI;
        public const float TwoPi = MathF.PI * 2f;

        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }

        public static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }

        public static float Clamp01(float value)
        {
            return Clamp(value, 0f, 1f);
        }

        /// <summary>Mischt a und b; t wird nicht begrenzt.</summary>
        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        /// <summary>Geht von current höchstens maxStep in Richtung target und schießt nie darüber hinaus.</summary>
        public static float Approach(float current, float target, float maxStep)
        {
            float delta = target - current;
            return MathF.Abs(delta) <= maxStep ? target : current + MathF.Sign(delta) * maxStep;
        }

        /// <summary>Bringt einen Winkel in den Bereich größer -Pi bis höchstens Pi.</summary>
        public static float WrapAngle(float radians)
        {
            float wrapped = MathF.IEEERemainder(radians, TwoPi);
            return wrapped <= -Pi ? wrapped + TwoPi : wrapped;
        }

        /// <summary>Weicher Übergang von 0 (bei edge0) nach 1 (bei edge1). Gleiche Kanten ergeben eine Stufe.</summary>
        public static float SmoothStep(float edge0, float edge1, float value)
        {
            if (edge0 == edge1)
            {
                return value < edge0 ? 0f : 1f;
            }

            float t = Clamp01((value - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
