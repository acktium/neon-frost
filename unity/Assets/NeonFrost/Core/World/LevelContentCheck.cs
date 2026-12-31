using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Prüft, ob eine Karte alles hat, was jede Ebene braucht: Laden, Baum, Schneemänner, Geschenke, Wohnungen, Bar, Geheimraum,
    /// genug Platz, einen fernen Aufzug und auf Bossebenen eine große Arena. Die Grenzen sind die des Generators der Vorlage.
    /// </summary>
    internal static class LevelContentCheck
    {
        private const int ShopCount = 1;

        // Weniger Auswahl ist kein Laden.
        private const int MinWares = 3;

        private const int TreeCount = 1;
        private const int MinSnowmen = 2;

        // Mehr davon stehen im Weg und sind nichts Besonderes mehr.
        private const int MaxSnowmen = 4;

        // Verteilt genug, dass man eines findet, ohne zu suchen.
        private const int MinPresents = 3;

        private const int MinHomes = 2;
        private const int MinBars = 1;
        private const int MinSecretRooms = 1;

        // Etwa 22 x 22 Kacheln: Darunter treten sich die Gegner auf die Füße, und niemand kann ausweichen.
        private const int MinWalkableTiles = 500;

        // Eine Etage im Turm ist etwa halb so groß wie eine Ebene.
        private const int MinStageTiles = 250;

        // Rund ein Bildschirm: Der Aufzug darf nicht schon am Start zu sehen sein.
        private const int MinElevatorTiles = 16;

        // Für die Bosse gebaut; in einer kleineren Arena reichen ihre Ansagen von Wand zu Wand.
        private const int MinArenaWidthTiles = 19;

        // Höhe zur Breite darüber.
        private const int MinArenaHeightTiles = 12;

        // Ein Kreis oder Rechteck, das auf den Pixel genau passt, soll nicht an der Rundung scheitern.
        private const float Rounding = 0.01f;

        public static void Run(LevelDef level, FloorState floor, List<LevelProblem> problems)
        {
            var measure = new LevelMeasure(level, floor.Map);
            var report = new Reporter(level, floor.Map, problems);
            bool isBossFloor = floor.Boss.Length > 0;
            if (floor.Def.Stages.Count > 0 && !isBossFloor)
            {
                report.AtLeast(measure.WalkableTiles, MinStageTiles, "begehbare Kacheln", "Mach die Etage größer oder nimm Wände weg.");
            }
            else
            {
                CheckStreet(measure, report);
            }

            if (measure.Lights == 0)
            {
                report.Warn("Die Karte hat kein Licht", "Lichter: 0", "Lege Einträge in lights an; fertige Karten haben 55 bis 100.");
            }

            if (measure.Pickups == 0)
            {
                report.Warn("Auf der Karte liegt nichts", "Fundstücke: 0", "Lege Einträge in pickups an; fertige Karten haben 8 bis 16.");
            }

            if (measure.ElevatorDistanceTiles < MinElevatorTiles)
            {
                report.Add("Der Aufzug ist zu nah am Start", Text(measure.ElevatorDistanceTiles) + " Kacheln, nötig " + MinElevatorTiles,
                    "Rücke Start und Aufzug auseinander.");
            }

            if (isBossFloor && (measure.ArenaWidthTiles < MinArenaWidthTiles - Rounding
                || measure.ArenaHeightTiles < MinArenaHeightTiles - Rounding))
            {
                report.Add("Die Arena ist zu klein", Text(measure.ArenaWidthTiles) + " x " + Text(measure.ArenaHeightTiles)
                    + " Kacheln, nötig " + MinArenaWidthTiles + " x " + MinArenaHeightTiles,
                    "Lege in zones ein Gebiet mit \"kind\": \"arena\" dieser Größe an.");
            }
        }

        // Was zu einer ganzen Ebene gehört. Eine Etage im Turm darf klein sein und muss davon nichts haben.
        private static void CheckStreet(LevelMeasure measure, Reporter report)
        {
            report.Exactly(measure.Shops, ShopCount, "Laden",
                "Lege in rooms genau einen Raum mit \"kind\": \"shop\" an, dazu die Station.");
            report.AtLeast(measure.Wares, MinWares, "Waren im Laden", "Lege Stücke mit \"priceCredits\" in pickups an.");
            report.Exactly(measure.Trees, TreeCount, "Weihnachtsbaum", "Stelle genau ein Ding der Art xmas_tree auf.");
            report.AtLeast(measure.Snowmen, MinSnowmen, "Schneemänner", "Stelle Dinge der Art snowman auf.");
            if (measure.Snowmen > MaxSnowmen)
            {
                report.Add("Zu viel auf der Karte", "Schneemänner: " + measure.Snowmen + ", höchstens " + MaxSnowmen,
                    "Entferne Dinge der Art snowman.");
            }

            report.AtLeast(measure.Presents, MinPresents, "Geschenke", "Stelle Dinge der Art gift auf.");
            report.AtLeast(measure.Homes, MinHomes, "Wohnungen", "Lege Räume mit \"kind\": \"home\" an.");
            report.AtLeast(measure.Bars, MinBars, "Bar", "Lege einen Raum mit \"kind\": \"bar\" an.");
            report.AtLeast(measure.SecretRooms, MinSecretRooms, "Geheimraum", "Lege einen Raum mit \"kind\": \"secret\" an.");
            report.AtLeast(measure.WalkableTiles, MinWalkableTiles, "begehbare Kacheln", "Mach die Karte größer oder nimm Wände weg.");
        }

        private static string Text(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private readonly struct Reporter
        {
            private readonly LevelDef level;
            private readonly TileMap map;
            private readonly List<LevelProblem> problems;

            public Reporter(LevelDef level, TileMap map, List<LevelProblem> problems)
            {
                this.level = level;
                this.map = map;
                this.problems = problems;
            }

            public void Exactly(int count, int wanted, string name, string remedy)
            {
                if (count != wanted)
                {
                    Add("Pflichtinhalt stimmt nicht", name + ": " + count + ", nötig genau " + wanted, remedy);
                }
            }

            public void AtLeast(int count, int wanted, string name, string remedy)
            {
                if (count < wanted)
                {
                    Add("Pflichtinhalt fehlt", name + ": " + count + ", nötig mindestens " + wanted, remedy);
                }
            }

            public void Add(string title, string thing, string remedy)
            {
                Report(title, thing, remedy, isWarning: false);
            }

            /// <summary>Spielbar, aber wahrscheinlich vergessen.</summary>
            public void Warn(string title, string thing, string remedy)
            {
                Report(title, thing, remedy, isWarning: true);
            }

            // Was fehlt, hat keinen Ort; genannt wird der Start, damit jeder Fund gleich aussieht.
            private void Report(string title, string thing, string remedy, bool isWarning)
            {
                Vec2 pos = level.BigStart;
                problems.Add(new LevelProblem(level.Id, title, thing, map.ToTile(pos.X), map.ToTile(pos.Y), remedy,
                    isWarning));
            }
        }
    }
}
