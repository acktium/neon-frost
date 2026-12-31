using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;

namespace NeonFrost.Core.Content.Rules
{
    /// <summary>Prüft, dass eine Karte zu ihrer Ebene passt: Nummer, Viertel, Aufträge, Gegner und Boss.</summary>
    internal static class LevelFloorRule
    {
        public static void Check(FloorDef floor, LevelDef level, string field, RuleReport report)
        {
            CheckResidents(floor, level, field, report);
            if (level.IsStage)
            {
                Report(report, field, "Turm-Etage als ganze Ebene eingetragen", level.Id + ": stage " + level.Stage,
                    "eine Karte ohne stage");
            }

            if (floor.Boss.Length > 0 && !HasBoss(floor, level))
            {
                Report(report, field, "Karte ohne Boss", level.Id, "eine Figur " + floor.Boss + " mit role boss");
            }
        }

        /// <summary>Eine Etage des Turms liegt unter der Spitze: gleiche Bewohner und Aufträge, aber nie der Boss.</summary>
        public static void CheckStage(FloorDef floor, LevelDef level, string field, RuleReport report)
        {
            CheckResidents(floor, level, field, report);
            foreach (LevelSpawn spawn in level.Spawns)
            {
                if (spawn.Role == SpawnRole.Boss)
                {
                    Report(report, field, "Boss auf einer Turm-Etage", level.Id + ": " + spawn.Kind,
                        "keine Figur mit role boss; er wartet an der Spitze");
                }
            }
        }

        private static bool HasBoss(FloorDef floor, LevelDef level)
        {
            foreach (LevelSpawn spawn in level.Spawns)
            {
                if (spawn.Role == SpawnRole.Boss && spawn.Kind == floor.Boss)
                {
                    return true;
                }
            }

            return false;
        }

        private static void CheckResidents(FloorDef floor, LevelDef level, string field, RuleReport report)
        {
            if (level.Floor != floor.Number)
            {
                Report(report, field, "Karte gehört zu einer anderen Ebene", level.Id + " gehört zu Ebene " + level.Floor,
                    "eine Karte für Ebene " + floor.Number);
            }

            if (level.DistrictNumber != (int)floor.District + 1)
            {
                Report(report, field, "Karte aus einem anderen Viertel", level.Id + ": district " + level.DistrictNumber,
                    ((int)floor.District + 1) + " (" + FieldRange.LowerFirst(floor.District.ToString()) + ")");
            }

            var objectives = new List<string>(floor.Objectives);
            foreach (LevelObjective objective in level.Objectives)
            {
                if (!objectives.Contains(objective.Type))
                {
                    Report(report, field, "Karte hat einen Auftrag, den die Ebene nicht kennt", level.Id + ": " + objective.Type,
                        string.Join(", ", objectives));
                }
            }

            foreach (LevelSpawn spawn in level.Spawns)
            {
                if (spawn.Role != SpawnRole.Boss && !floor.EnemyMix.ContainsKey(spawn.Kind))
                {
                    Report(report, field, "Karte hat eine Figur, die die Ebene nicht kennt", level.Id + ": " + spawn.Kind,
                        "eine Kennung aus enemyMix");
                    return;
                }
            }
        }

        private static void Report(RuleReport report, string field, string title, string actual, string allowed)
        {
            report.Broken(field, title, actual, allowed, "Die Ebene wäre nicht so spielbar wie beschrieben.",
                "Berichtige die Ebene oder die Karte.");
        }
    }
}
