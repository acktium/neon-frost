using System.Collections.Generic;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Hält Farben und Schriftgrößen, die HUD und Menüs gemeinsam haben.</summary>
    public static class HudStyle
    {
        /// <summary>Abstand aller Anzeigen zum Bildrand.</summary>
        public const float Margin = 12f;

        public const float SmallFont = 13f;
        public const float NormalFont = 16f;
        public const float BigFont = 22f;

        /// <summary>So viel bleibt von einer Anzeige stehen, unter der etwas Wichtiges liegt.</summary>
        public const float CoveredAlpha = 0.4f;

        public static Rgba Panel => new Rgba(10, 14, 28, 190);
        public static Rgba BarBack => new Rgba(38, 44, 66, 230);
        public static Rgba Text => new Rgba(235, 240, 255);
        public static Rgba Dim => new Rgba(172, 182, 208);
        public static Rgba Cyan => new Rgba(80, 220, 255);
        public static Rgba Amber => new Rgba(255, 190, 90);
        public static Rgba Good => new Rgba(96, 220, 130);
        public static Rgba Warn => new Rgba(240, 210, 80);
        public static Rgba Danger => new Rgba(255, 84, 84);
        public static Rgba Shield => new Rgba(90, 150, 255);

        /// <summary>Farbe eines Bruders: Kai blaugrün, Milo pink, wie Fadenkreuz und Marker.</summary>
        public static Rgba OfBrother(int brother)
        {
            return brother == 0 ? new Rgba(72, 226, 255) : new Rgba(255, 86, 214);
        }

        /// <summary>Textschlüssel des Namens eines Bruders.</summary>
        public static string NameKey(int brother)
        {
            return brother == 0 ? "hud.kai" : "hud.milo";
        }

        /// <summary>Macht alle Elemente ab from durchsichtiger.</summary>
        public static void Fade(List<UiItem> items, int from, float factor)
        {
            if (factor >= 1f)
            {
                return;
            }

            for (int i = from; i < items.Count; i++)
            {
                UiItem item = items[i];
                item.Color = item.Color.Faded(factor);
                item.BackColor = item.BackColor.Faded(factor);
                items[i] = item;
            }
        }
    }
}
