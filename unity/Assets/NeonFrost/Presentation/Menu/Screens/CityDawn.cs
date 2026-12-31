using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeichnet den Sieg: Fenster um Fenster geht das Licht wieder an, dahinter wird es Morgen.</summary>
    internal static class CityDawn
    {
        /// <summary>So viel Licht brennt schon in der ersten Sekunde.</summary>
        public const float FirstLight = 0.22f;

        /// <summary>Anteil der erleuchteten Fenster nach so vielen Sekunden, 0 bis 1.</summary>
        public static float LightAt(MenuTuning tuning, float seconds)
        {
            return FirstLight + (1f - FirstLight) * MathUtil.Clamp01(seconds / tuning.DawnLightSeconds);
        }

        /// <summary>Wie weit der Morgen ist, 0 bis 1, weich an beiden Enden.</summary>
        public static float SunAt(MenuTuning tuning, float seconds)
        {
            float t = MathUtil.Clamp01(seconds / tuning.DawnSunSeconds);
            return t * t * (3f - 2f * t);
        }

        /// <param name="ending">Bestimmt, wie weit die Sonne aufgeht.</param>
        /// <param name="snow">Schneefall mit dem Wind dieses Endes.</param>
        /// <param name="darkness">Schleier darüber, damit Text lesbar bleibt.</param>
        public static void Paint(List<UiItem> ui, ScreenServices services, EndingDef ending, SnowFall snow, float seconds, byte darkness)
        {
            MenuTuning tuning = services.Content.Tuning.Menu;
            var look = new CityLook
            {
                Seconds = services.Seconds, Lit = LightAt(tuning, seconds), Sun = SunAt(tuning, seconds) * ending.SunShare
            };
            services.City.PaintWithSnow(ui, look, darkness, snow);
        }
    }
}
