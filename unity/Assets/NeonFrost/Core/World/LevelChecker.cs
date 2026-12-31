using System;
using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Prüft eine Karte auf Spielbarkeit: Alles, was die Brüder brauchen, ist zu Fuß erreichbar, ohne etwas zu zerstören, und
    /// niemand steckt fest. Gerechnet wird mit denselben Kacheln und Prop-Körpern wie im Spiel. Türen und Energiebarrieren
    /// gelten als offen, Fenster nicht.
    /// </summary>
    public sealed class LevelChecker
    {
        /// <summary>Radius der Brüder an Wänden mit etwas Reserve, damit kein Haarspalt als Weg zählt.</summary>
        public const float CheckRadiusPx = 12f;

        // Einen Fund hebt man im Vorbeigehen auf; so nah muss man herankommen.
        private const float PickupReachPx = 24f;

        // So viel eines Raums muss begehbar sein; der Rest darf hinter Möbeln liegen.
        private const float RoomShare = 0.7f;
        private const float RoomMarginPx = 12f;

        private const string TargetPlaceholder = "{target}";

        private static readonly IReadOnlyList<string> Themes = new[]
        {
            "undercity", "neon_bazaar", "frost_harbor", "corporate", "north_tower"
        };

        private readonly ContentDb content;
        private readonly LevelDef level;
        private readonly FloorState floor;
        private readonly ReachMap reach;
        private readonly LevelProbe probe;

        private LevelChecker(ContentDb content, LevelDef level)
        {
            this.content = content;
            this.level = level;
            floor = BuildFloor(content, level);
            reach = new ReachMap(floor, CheckRadiusPx, canOpenLocked: true);
            probe = new LevelProbe(level, floor, reach);
        }

        /// <summary>Prüft eine Karte; eine leere Liste heißt: spielbar.</summary>
        public static IReadOnlyList<LevelProblem> Check(ContentDb content, LevelDef level)
        {
            return new LevelChecker(content, level).Run();
        }

        /// <summary>Zählt Räume, Dinge und Maße einer Karte, ob sie spielbar ist oder nicht.</summary>
        public static LevelMeasure Measure(ContentDb content, LevelDef level)
        {
            return new LevelMeasure(level, new TileMap(level, content.Tuning.Tiles.Kinds));
        }

        private IReadOnlyList<LevelProblem> Run()
        {
            CheckTheme();
            CheckDoorTiles();
            if (!reach.FloodFrom(level.BigStart))
            {
                probe.Report("Der Start ist verstellt", "Startpunkt von Kai", level.BigStart, LevelProbe.BlockedRemedy);
                return probe.Problems;
            }

            probe.Need(reach.Contains(level.SmallStart), "Startpunkt von Milo", level.SmallStart);
            probe.Need(reach.Contains(level.Elevator.Position), "Aufzug (" + level.Elevator.Prop + ")", level.Elevator.Position);
            CheckObjectives();
            CheckStations();
            CheckRooms();
            CheckPickups();
            LevelSpawnCheck.Run(content, probe);
            LevelContentCheck.Run(level, floor, probe.Problems);
            return probe.Problems;
        }

        private static FloorState BuildFloor(ContentDb content, LevelDef level)
        {
            Defs.FloorDef def = FloorBuilder.FloorOf(content, level.Floor);
            var floor = new FloorState(def, level, new TileMap(level, content.Tuning.Tiles.Kinds), def.StageOf(level.Id));
            foreach (LevelProp entry in level.Props)
            {
                var prop = new Prop(floor.NextId(), entry, content.Props[entry.Kind]);
                PropInteractionDef use = prop.Def.Interaction;
                prop.State.IsBodyOpen = use != null && use.Kind == PropInteractionKind.CellBarrier;
                floor.PropList.Add(prop);
            }

            floor.PropGrid = new PropGrid(floor.Map, floor.PropList);
            return floor;
        }

        private void CheckTheme()
        {
            foreach (string theme in Themes)
            {
                if (theme == level.Theme)
                {
                    return;
                }
            }

            probe.Report("Das Viertel gibt es nicht", "theme \"" + level.Theme + "\"", Vec2.Zero,
                "Erlaubt sind: " + string.Join(", ", Themes) + ".");
        }

        private void CheckDoorTiles()
        {
            var listed = new HashSet<int>();
            foreach (LevelDoor door in level.Doors)
            {
                listed.Add(door.TileY * level.WidthTiles + door.TileX);
                string wanted = door.IsLocked ? TileKeys.LockedDoor : TileKeys.Door;
                string found = floor.Map.At(door.TileX, door.TileY).Id;
                if (found != wanted)
                {
                    probe.Report("Tür und Kachel passen nicht zusammen", "Tür " + door.Id + ", dort liegt \"" + found + "\"",
                        floor.Map.CenterOf(door.TileX, door.TileY),
                        "Trage in tiles das Zeichen für \"" + wanted + "\" ein oder berichtige doors.");
                }
            }

            for (int i = 0; i < level.TileKinds.Count; i++)
            {
                bool isDoor = level.TileKinds[i] == TileKeys.Door || level.TileKinds[i] == TileKeys.LockedDoor;
                if (isDoor && !listed.Contains(i))
                {
                    probe.Report("Türkachel ohne Eintrag", "Kachel \"" + level.TileKinds[i] + "\"",
                        floor.Map.CenterOf(i % level.WidthTiles, i / level.WidthTiles),
                        "Ergänze die Tür in doors, sonst geht sie nie auf.");
                }
            }
        }

        private void CheckObjectives()
        {
            foreach (LevelObjective objective in level.Objectives)
            {
                string name = "Auftragsziel " + objective.Tag + " (" + objective.Type + ")";
                foreach (string key in objective.Props)
                {
                    Prop prop = floor.FindProp(key);
                    probe.Need(reach.Touches(prop.Body, LevelProbe.ReachPx), name + ", " + Describe(prop), prop.Pos);
                }

                foreach (string key in objective.Spawns)
                {
                    LevelSpawn spawn = SpawnOf(key);
                    probe.Need(probe.IsNear(spawn.Position, LevelProbe.ReachPx),
                        name + ", Figur " + spawn.Kind + " (" + key + ")", spawn.Position);
                }

                CheckTargetName(objective, name);
            }
        }

        private void CheckTargetName(LevelObjective objective, string name)
        {
            ObjectiveDef def = content.Objectives[objective.Type];
            bool needsName = Mentions(def.Titles) || Mentions(def.Descriptions);
            bool isBoss = objective.Spawns.Count > 0 && content.Bosses.Contains(SpawnOf(objective.Spawns[0]).Kind);
            if (needsName && !isBoss && objective.TargetName.Length == 0)
            {
                probe.Report("Der Zielperson fehlt ein Name", name, SpotOf(objective),
                    "Ergänze target mit dem Namen, den die Auftragstexte nennen sollen.");
            }
        }

        private static bool Mentions(IReadOnlyList<string> texts)
        {
            foreach (string text in texts)
            {
                if (text.Contains(TargetPlaceholder))
                {
                    return true;
                }
            }

            return false;
        }

        private void CheckStations()
        {
            foreach (LevelStation station in level.Stations)
            {
                string name = "Station " + station.Kind;
                if (station.Prop.Length > 0)
                {
                    // Die Mitte eines Geräts liegt in seinem Körper; bedient wird es vom Rand aus.
                    Prop prop = floor.FindProp(station.Prop);
                    probe.Need(reach.Touches(prop.Body, LevelProbe.ReachPx), name + ", " + Describe(prop), prop.Pos);
                }
                else
                {
                    probe.Need(probe.IsNear(station.Position, LevelProbe.ReachPx), name, station.Position);
                }

                foreach (Vec2 slot in station.OfferSlots)
                {
                    probe.Need(probe.IsNear(slot, LevelProbe.ReachPx), name + ", Platz für Ware", slot);
                }
            }
        }

        private void CheckRooms()
        {
            foreach (LevelRoom room in level.Rooms)
            {
                RectF area = InsideOf(room.Tiles);
                if (room.Kind != RoomKind.Secret && reach.ShareOf(area) < RoomShare)
                {
                    probe.Report("Der Raum ist zugestellt", "Raum " + room.Id + " (" + room.Kind + ")", area.Center,
                        "Mindestens " + RoomShare.ToString("P0", CultureInfo.InvariantCulture)
                            + " seiner freien Fläche müssen begehbar sein.");
                }
            }
        }

        private void CheckPickups()
        {
            foreach (LevelPickup pickup in level.Pickups)
            {
                if (!probe.IsInSecretRoom(pickup.Position))
                {
                    probe.Need(probe.IsNear(pickup.Position, PickupReachPx), "Fund " + pickup.Item, pickup.Position);
                }
            }
        }

        private RectF InsideOf(TileRect tiles)
        {
            float size = level.TileSizePx;
            return new RectF(tiles.X * size + RoomMarginPx, tiles.Y * size + RoomMarginPx,
                tiles.Width * size - 2f * RoomMarginPx, tiles.Height * size - 2f * RoomMarginPx);
        }

        private LevelSpawn SpawnOf(string key)
        {
            foreach (LevelSpawn spawn in level.Spawns)
            {
                if (spawn.Id == key)
                {
                    return spawn;
                }
            }

            throw new InvalidOperationException("Figur " + key + " fehlt auf der Karte " + level.Id + ".");
        }

        private Vec2 SpotOf(LevelObjective objective)
        {
            return objective.Spawns.Count > 0 ? SpawnOf(objective.Spawns[0]).Position : floor.FindProp(objective.Props[0]).Pos;
        }

        private static string Describe(Prop prop)
        {
            return prop.Def.Id + " (" + prop.Key + ")";
        }
    }
}
