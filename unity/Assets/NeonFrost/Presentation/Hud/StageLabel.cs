using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Nennt den Ort: "Ebene 3: Neonmarkt" oder, wo eine Ebene Etagen hat, "End Tower, Etage 2 von 5". Texte, die von einer
    /// Ebene sprechen, haben dort eine eigene Fassung mit angehängtem "_stage".
    /// </summary>
    public static class StageLabel
    {
        /// <summary>Höhe der Zeile unter der Karte.</summary>
        private const float Height = 20f;

        // So viel braucht die Zeile in Lesegröße; eine schmale Karte ist schmaler.
        private const float MinWidth = 204f;
        private const string Suffix = "_stage";

        public static bool HasStages(FloorDef floor)
        {
            return floor.Stages.Count > 0;
        }

        /// <param name="stage">Etage ab 1.</param>
        public static string Of(UiTexts texts, FloorDef floor, int stage)
        {
            return HasStages(floor)
                ? texts.Fill("hud.stage_banner", "name", floor.Name, "text", texts.Fill("hud.stage_number", stage, floor.LastStage))
                : texts.Fill("hud.floor_banner", "n", texts.Number(floor.Number), "name", floor.Name);
        }

        /// <summary>Zweite Zeile zum Ort: der Name der Etage, sonst das Viertel.</summary>
        public static string Detail(FloorState floor)
        {
            return HasStages(floor.Def) ? floor.Def.Stages[floor.Stage - 1].Name : floor.Def.DistrictName;
        }

        /// <summary>Schlüssel des Textes in der Fassung für Etagen, wenn die Ebene welche hat.</summary>
        public static string KeyFor(FloorState floor, string key)
        {
            return HasStages(floor.Def) ? key + Suffix : key;
        }

        /// <summary>Dasselbe für Texte zum Rückfall: Von der untersten Etage geht es eine ganze Ebene zurück.</summary>
        public static string SetbackKeyFor(FloorState floor, string key)
        {
            return floor.Stage > 1 ? key + Suffix : key;
        }

        /// <summary>Fläche der kleinen Karte samt der Zeile darunter; ohne Etagen nur die Karte.</summary>
        public static RectF Around(FloorState floor, RectF map)
        {
            float width = System.MathF.Max(map.Width, MinWidth);
            return HasStages(floor.Def) ? new RectF(map.Right - width, map.Y, width, map.Height + Height) : map;
        }

        /// <summary>Die Etage als Zeile unter der kleinen Karte; auf Ebenen ohne Etagen nichts.</summary>
        /// <param name="map">Fläche aus Around.</param>
        public static void PaintUnderMap(List<UiItem> ui, UiTexts texts, FloorState floor, RectF map)
        {
            if (HasStages(floor.Def))
            {
                var line = new RectF(map.X, map.Bottom - Height, map.Width, Height);
                ui.Add(UiItem.Panel(line, new Rgba(6, 9, 20, 215)));
                ui.Add(TextFit.Line(new RectF(line.X + 4f, line.Y, line.Width - 8f, Height), Of(texts, floor.Def, floor.Stage),
                    HudStyle.SmallFont, HudStyle.Text, UiAlign.Right));
            }
        }
    }
}
