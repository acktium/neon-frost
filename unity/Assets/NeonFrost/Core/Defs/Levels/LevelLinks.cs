using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Levels
{
    /// <summary>Prüft, dass Kennungen innerhalb einer Leveldatei ein Ziel haben: Props, Figuren, Räume, Marken.</summary>
    internal static class LevelLinks
    {
        public static void Check(LevelDef level, FieldReader file)
        {
            var props = new HashSet<string>();
            var spawns = new HashSet<string>();
            var rooms = new HashSet<int>();
            foreach (LevelProp prop in level.Props)
            {
                AddUnique(file, props, prop.Id, "props");
            }

            foreach (LevelSpawn spawn in level.Spawns)
            {
                AddUnique(file, spawns, spawn.Id, "spawns");
            }

            foreach (LevelRoom room in level.Rooms)
            {
                rooms.Add(room.Id);
            }

            Need(file, props, level.Elevator.Prop, "elevator");
            foreach (LevelObjective objective in level.Objectives)
            {
                NeedAll(file, props, objective.Props, "objectives");
                NeedAll(file, spawns, objective.Spawns, "objectives");
                if (objective.Props.Count + objective.Spawns.Count == 0)
                {
                    file.ReportRule("objectives", "Auftrag ohne Ziel", objective.Tag, "mindestens ein Prop oder eine Figur",
                        "Der Auftrag wäre nie erledigt, der Aufzug bliebe zu.", "Trage die Kennung des Ziels in props oder spawns ein.");
                }
            }

            foreach (LevelDoor door in level.Doors)
            {
                NeedOptional(file, props, door.BarrierProp, "doors");
                NeedRooms(file, rooms, door.Rooms, "doors");
            }

            foreach (LevelBuilding building in level.Buildings)
            {
                NeedRooms(file, rooms, building.Rooms, "buildings");
            }

            foreach (LevelStation station in level.Stations)
            {
                NeedOptional(file, props, station.Prop, "stations");
                NeedOptional(file, spawns, station.Spawn, "stations");
            }

            foreach (LevelSecurity device in level.Security)
            {
                Need(file, props, device.Prop, "security");
            }

            foreach (LevelLight light in level.Lights)
            {
                Need(file, props, light.Prop, "lights");
            }
        }

        private static void AddUnique(FieldReader file, HashSet<string> known, string id, string list)
        {
            if (!known.Add(id))
            {
                file.ReportRule(list, "Kennung doppelt vergeben", "\"" + id + "\"", "jede Kennung einmal je Datei",
                    ProblemFactory.DefaultConsequence, "Benenne einen der beiden Einträge um.");
            }
        }

        private static void NeedOptional(FieldReader file, HashSet<string> known, string id, string list)
        {
            if (id.Length > 0)
            {
                Need(file, known, id, list);
            }
        }

        private static void NeedAll(FieldReader file, HashSet<string> known, IReadOnlyList<string> ids, string list)
        {
            foreach (string id in ids)
            {
                Need(file, known, id, list);
            }
        }

        private static void NeedRooms(FieldReader file, HashSet<int> known, IReadOnlyList<int> ids, string list)
        {
            foreach (int id in ids)
            {
                if (!known.Contains(id))
                {
                    Report(file, "Raum " + id, list);
                }
            }
        }

        private static void Need(FieldReader file, HashSet<string> known, string id, string list)
        {
            if (!known.Contains(id))
            {
                Report(file, "\"" + id + "\"", list);
            }
        }

        private static void Report(FieldReader file, string actual, string list)
        {
            file.ReportRule(list, "Kennung gibt es in dieser Karte nicht", actual, "eine Kennung aus derselben Datei",
                ProblemFactory.DefaultConsequence, "Berichtige die Kennung oder lege den Eintrag an.");
        }
    }
}
