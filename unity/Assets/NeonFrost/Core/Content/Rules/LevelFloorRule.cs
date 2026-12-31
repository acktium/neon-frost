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

            bool hasBoss = false;
            foreach (LevelSpawn spawn in level.Spawns)
            {
                hasBoss |= spawn.Role == SpawnRole.Boss && spawn.Kind == floor.Boss;
                if (spawn.Role != SpawnRole.Boss && !floor.EnemyMix.ContainsKey(spawn.Kind))
                {
                    Report(report, field, "Karte hat eine Figur, die die Ebene nicht kennt", level.Id + ": " + spawn.Kind,
                        "eine Kennung aus enemyMix");
                    return;
                }
            }

            if (floor.Boss.Length > 0 && !hasBoss)
            {
                Report(report, field, "Karte ohne Boss", level.Id, "eine Figur " + floor.Boss + " mit role boss");
            }
        }

        private static void Report(RuleReport report, string field, string title, string actual, string allowed)
        {
            report.Broken(field, title, actual, allowed, "Die Ebene wäre nicht so spielbar wie beschrieben.",
                "Berichtige die Ebene oder die Karte.");
        }
    }
}
