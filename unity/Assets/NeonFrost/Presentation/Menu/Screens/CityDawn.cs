using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeichnet den Sieg: Fenster um Fenster geht das Licht wieder an, dahinter wird es Morgen.</summary>
    internal static class CityDawn
    {
        // So viel Licht brennt schon in der ersten Sekunde.
        private const float FirstLight = 0.22f;

        // Oberkante und Höhe je Häuserreihe, von hinten nach vorn; die Breite füllt das Bild.
        private static readonly IReadOnlyList<Vec2> Rows = new[]
        {
            new Vec2(270f, 255f), new Vec2(370f, 245f), new Vec2(490f, 230f)
        };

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

        /// <param name="darkness">Schleier darüber, damit Text lesbar bleibt.</param>
        public static void Paint(List<UiItem> ui, HudIcons icons, MenuTuning tuning, float seconds, byte darkness)
        {
            ui.Add(UiItem.Sprite(ScreenArt.Whole, icons.NightSky, Rgba.White));
            ui.Add(UiItem.Sprite(ScreenArt.Whole, icons.Skyline, Rgba.White.Faded(SunAt(tuning, seconds))));
            for (int i = 0; i < Rows.Count; i++)
            {
                var place = new RectF(0f, Rows[i].X, ViewPlan.LogicalWidth, Rows[i].Y);
                ui.Add(UiItem.Sprite(place, icons.CityDark[i], Rgba.White));
                ui.Add(UiItem.Sprite(place, icons.CityLit[i], Rgba.White.Faded(LightAt(tuning, seconds))));
            }

            ui.Add(UiItem.Sprite(new RectF(0f, 622f, ViewPlan.LogicalWidth, 98f), icons.CityFront, Rgba.White));
            ui.Add(UiItem.Panel(ScreenArt.Whole, new Rgba(6, 8, 20, darkness)));
        }
    }
}
