using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Prüft, was eine Etage des Turms braucht: einen Auftrag, Nachschub, Verstecke, Lampen und den Balkon. Baum,
    /// Schneemänner, Geschenke, Wohnungen und Bar sind im Turm erlaubt, aber keine Pflicht.
    /// </summary>
    internal static class StageContentCheck
    {
        // Eine Etage ist nur ein Fünftel der Ebene; mehr Aufträge machten den Aufstieg lang statt spannend.
        private const int ObjectiveCount = 1;

        private const int MaxShops = 1;

        // Weniger Auswahl ist kein Laden.
        private const int MinWares = 3;

        // Laden oder Automat: Zwischen den Etagen gibt es kein Lagerfeuer.
        private const int MinSupplies = 1;

        // Eines je Bruder.
        private const int MinHideouts = 2;

        // Genug, dass eine gelöschte Lampe einen Weg im Dunkeln öffnet.
        private const int MinLamps = 4;

        private const int BalconyCount = 1;

        public static void Run(LevelDef level, FloorState floor, LevelMeasure measure, LevelReporter report)
        {
            report.Exactly(level.Objectives.Count, ObjectiveCount, "Aufträge", "Lass in objectives genau einen Eintrag stehen.");
            if (measure.Shops > MaxShops)
            {
                report.Add("Zu viel auf der Karte", "Läden: " + measure.Shops + ", höchstens " + MaxShops, "Lass nur einen Laden stehen.");
            }

            if (measure.Shops > 0)
            {
                report.AtLeast(measure.Wares, MinWares, "Waren im Laden", "Lege Stücke mit \"priceCredits\" in pickups an.");
            }

            report.AtLeast(CountSupplies(level), MinSupplies, "Laden oder Automat", "Lege eine Station der Art shop oder vending an.");
            report.AtLeast(CountProps(floor, PropInteractionKind.Hideout), MinHideouts, "Verstecke",
                "Stelle Dinge der Art locker oder dumpster auf.");
            report.AtLeast(CountProps(floor, PropInteractionKind.LightSwitch), MinLamps, "schaltbare Lampen",
                "Stelle Dinge der Art streetlamp oder neon_sign auf.");
            report.Exactly(CountBalconies(level), BalconyCount, "Balkon",
                "Lege in zones genau ein Rechteck mit \"kind\": \"balcony\" an; nördlich davon liegt die Aussicht.");
        }

        private static int CountSupplies(LevelDef level)
        {
            int count = 0;
            foreach (LevelStation station in level.Stations)
            {
                count += station.Kind == StationKind.Shop || station.Kind == StationKind.Vending ? 1 : 0;
            }

            return count;
        }

        private static int CountProps(FloorState floor, PropInteractionKind kind)
        {
            int count = 0;
            foreach (Prop prop in floor.PropList)
            {
                count += prop.Def.Interaction != null && prop.Def.Interaction.Kind == kind ? 1 : 0;
            }

            return count;
        }

        private static int CountBalconies(LevelDef level)
        {
            int count = 0;
            foreach (LevelZone zone in level.Zones)
            {
                count += zone.Kind == ZoneKind.Balcony && zone.WidthPx > 0f ? 1 : 0;
            }

            return count;
        }
    }
}
