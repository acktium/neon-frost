using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>
    /// Rechnet die letzte Farbkorrektur der Vorlage (fx.py): helle Flächen weich auffangen, dann etwas mehr Kontrast, dazu ein
    /// kühler Ton, den die Sonne zurücknimmt. Ohne das Auffangen blenden Schnee und Lampen.
    /// </summary>
    public static class PictureGrade
    {
        private const float SoftFrom = 0.82f;
        private const float SoftRoom = 1f - SoftFrom;
        private const float ContrastShare = 0.13f;
        private const float CoolShare = 0.6f;
        private const float SunWarmth = 0.8f;

        /// <summary>Helligkeit 0 bis 1, wie sie im Bild steht (sRGB), nach der Korrektur.</summary>
        public static float Tone(float value)
        {
            float soft = value <= SoftFrom ? value : SoftFrom + SoftRoom * (1f - MathF.Exp(-(value - SoftFrom) / SoftRoom));
            float contrast = soft * soft * (3f - 2f * soft);
            return MathUtil.Lerp(soft, contrast, ContrastShare);
        }

        /// <summary>Dieselbe Korrektur für lineares Licht; Unity rechnet seine Bildwirkung darin.</summary>
        public static float LinearTone(float linear)
        {
            return ToLinear(Tone(ToPicture(linear)));
        }

        /// <summary>Anteil des kühlen Tons bei dieser Sonne (0 bis 1).</summary>
        public static float Coolness(float sun)
        {
            return CoolShare * (1f - SunWarmth * MathUtil.Clamp(sun, 0f, 1f));
        }

        /// <summary>Anteil des kühlen Tons in dieser Ansicht; Sonne und warme Jahreszeiten nehmen ihn zurück.</summary>
        public static float Coolness(in WeatherLook weather)
        {
            return Coolness(weather.Sun) * (1f - weather.Warmth);
        }

        private static float ToPicture(float linear)
        {
            return linear <= 0.0031308f ? linear * 12.92f : 1.055f * MathF.Pow(linear, 1f / 2.4f) - 0.055f;
        }

        private static float ToLinear(float picture)
        {
            return picture <= 0.04045f ? picture / 12.92f : MathF.Pow((picture + 0.055f) / 1.055f, 2.4f);
        }
    }
}
