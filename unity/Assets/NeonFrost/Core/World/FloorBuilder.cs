using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Baut aus einer Karte und dem Gepäck der Brüder eine frische Ebene. Die Reihenfolge der Schritte ist fest, damit
    /// gleiche Startzahl gleiche Kennungen und gleiche Würfe ergibt; Neues kommt ans Ende.
    /// </summary>
    internal static class FloorBuilder
    {
        // Eigener Zufallsstrom für die Wahl der Karte, neben den fünf des FloorContext.
        private const ulong LevelStream = 6UL;

        /// <summary>Baut die Ebene, auf der der Lauf steht, mit der Karte run.Level.</summary>
        public static FloorContext Build(ContentDb content, BlockLibrary blocks, RunState run, List<SimEvent> events)
        {
            return Build(content, blocks, run, content.Levels[run.Level], events);
        }

        /// <summary>Baut die Ebene mit einer beliebigen Karte; so spielen Tests auf kleinen eigenen Karten.</summary>
        public static FloorContext Build(ContentDb content, BlockLibrary blocks, RunState run, LevelDef level, List<SimEvent> events)
        {
            FloorDef def = FloorOf(content, run.Floor);
            var floor = new FloorState(def, level, new TileMap(level, content.Tuning.Tiles.Kinds), run.Stage)
            {
                Season = run.SeasonOf(def)
            };
            var c = new FloorContext(content, blocks, run, floor, events);
            AddBrothers(c);
            AddProps(c);
            AddDoors(c);
            AddNpcs(c);
            AddPickups(c);
            AddObjectives(c);
            AddStations(c);
            AddElevator(c);
            floor.Weather.Current = c.Tuning.Weather.StartOf(floor.Season);

            // Schon hier, nicht erst im ersten Schritt: Fiele dort vorher Beute, stünden die Kennungen der Funde durcheinander.
            StationWares.StockUp(c);
            StreetLanes.Find(floor);
            GangCorners.Prepare(c);
            SlotSpot.Place(c);
            LampService.FindOwners(floor);
            CampfireService.EnterFloor(c);
            return c;
        }

        /// <summary>Lost eine der Karten der Ebene oder Etage aus; derselbe Lauf bekommt dieselbe.</summary>
        public static string PickLevel(ContentDb content, RunState run)
        {
            // Eigener Strom, damit eine zusätzliche Karte keinen anderen Wurf der Ebene verschiebt.
            return new Math.Rng(FloorContext.SeedOf(run), LevelStream).Pick(FloorOf(content, run.Floor).LevelsOn(run.Stage));
        }

        public static FloorDef FloorOf(ContentDb content, int number)
        {
            return FindFloor(content, number)
                ?? throw new System.InvalidOperationException("Ebene " + number + " gibt es nicht in Content/floors.");
        }

        /// <summary>Wie FloorOf, aber null, wenn es die Ebene nicht gibt.</summary>
        public static FloorDef FindFloor(ContentDb content, int number)
        {
            foreach (FloorDef floor in content.Floors.All)
            {
                if (floor.Number == number)
                {
                    return floor;
                }
            }

            return null;
        }

        private static void AddBrothers(FloorContext c)
        {
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                var brother = (BrotherId)i;
                BrotherLoadout loadout = c.Run.LoadoutOf(brother);
                if (loadout != null)
                {
                    LoadoutService.Restore(c, loadout, brother == BrotherId.Big ? c.Floor.Level.BigStart : c.Floor.Level.SmallStart);
                }
            }
        }

        private static void AddProps(FloorContext c)
        {
            foreach (LevelProp level in c.Floor.Level.Props)
            {
                PropDef def = c.Content.Props[level.Kind];
                c.Floor.PropList.Add(new Prop(c.Floor.NextId(), level, def) { Health = def.Health });
            }

            c.Floor.PropGrid = new PropGrid(c.Map, c.Floor.PropList);
            foreach (LevelSecurity device in c.Floor.Level.Security)
            {
                c.Floor.FindProp(device.Prop).State.AimRadians = device.FacingDegrees * Math.MathUtil.DegreesToRadians;
            }
        }

        private static void AddDoors(FloorContext c)
        {
            foreach (LevelDoor level in c.Floor.Level.Doors)
            {
                var door = new Door(c.Floor.NextId(), level);
                door.State.IsLocked = level.IsLocked;
                c.Floor.DoorList.Add(door);
            }
        }

        private static void AddNpcs(FloorContext c)
        {
            IReadOnlyList<LevelSpawn> leftOut = SoloPopulation.LeftOut(c);
            foreach (LevelSpawn spawn in c.Floor.Level.Spawns)
            {
                if (SoloPopulation.Contains(leftOut, spawn))
                {
                    continue;
                }

                c.Floor.NpcList.Add(Spawner.Create(c, spawn.Kind, new NpcOrigin(spawn), spawn.Faction,
                    LateElites.AffixesOf(c, spawn)));
            }
        }

        private static void AddPickups(FloorContext c)
        {
            foreach (LevelPickup level in c.Floor.Level.Pickups)
            {
                if (level.IsEarlyGun || c.Blocks.CanAppear(c.Content, level.Item))
                {
                    string item = level.IsEarlyGun ? LootRolls.PickEarlyGun(c) : level.Item;
                    int amount = AmountOf(c, level);
                    if (item.Length == 0)
                    {
                        continue;
                    }

                    if (level.PriceCredits == 0)
                    {
                        LootRolls.ThinOutHealing(c, ref item, ref amount);
                    }

                    c.Floor.PickupList.Add(new Pickup(c.Floor.NextId(), item)
                    {
                        Pos = level.Position,
                        PrevPos = level.Position,
                        Amount = amount,
                        PriceCredits = level.PriceCredits
                    });
                }
                else
                {
                    NotePlannedPickup(c, level.Item);
                }
            }
        }

        private static int AmountOf(FloorContext c, LevelPickup level)
        {
            Defs.Tuning.LootTuning loot = c.Tuning.Loot;
            return level.Amount > 0 ? level.Amount
                : level.Item == PickupKeys.Credits ? loot.FloorCredits + loot.FloorCreditsPerFloor * c.Floor.Number : 1;
        }

        private static void NotePlannedPickup(FloorContext c, string item)
        {
            if (c.Content.Weapons.Contains(item))
            {
                NotProgrammed.Add(c.Floor, item, c.Content.Weapons[item].Behavior);
            }
            else
            {
                NotProgrammed.Add(c.Floor, item, c.Content.Items[item].Use);
            }
        }

        private static void AddObjectives(FloorContext c)
        {
            foreach (LevelObjective level in c.Floor.Level.Objectives)
            {
                ObjectiveDef def = c.Content.Objectives[level.Type];
                var objective = new Objective(c.Floor.NextId(), level, def);
                foreach (string prop in level.Props)
                {
                    objective.TargetList.Add(c.Floor.FindProp(prop).Id);
                }

                foreach (string spawn in level.Spawns)
                {
                    objective.TargetList.Add(FindSpawn(c.Floor, spawn).Id);
                }

                NameTarget(c, level, objective);
                c.Floor.ObjectiveList.Add(objective);
                ObjectiveGoal goal = c.Blocks.Goal(def.Id);
                if (goal == null)
                {
                    NotProgrammed.Add(c.Floor, def.Id, def.Goal);
                }
                else
                {
                    goal.Prepare(c, objective);
                }
            }
        }

        /// <summary>Gibt der Zielperson den Namen, den die Karte nennt; die Texte dazu setzt ObjectiveTexts.</summary>
        private static void NameTarget(FloorContext c, LevelObjective level, Objective objective)
        {
            Npc target = objective.TargetList.Count > 0 ? c.Floor.FindNpc(objective.TargetList[0]) : null;
            if (target != null && level.TargetName.Length > 0)
            {
                target.Name = level.TargetName;
            }
        }

        private static void AddStations(FloorContext c)
        {
            foreach (LevelStation level in c.Floor.Level.Stations)
            {
                var station = new Station(c.Floor.NextId(), level)
                {
                    NpcId = string.IsNullOrEmpty(level.Spawn) ? 0 : FindSpawn(c.Floor, level.Spawn).Id,
                    PropId = string.IsNullOrEmpty(level.Prop) ? 0 : c.Floor.FindProp(level.Prop).Id
                };
                c.Floor.Stations.StationList.Add(station);
                if (level.Kind == StationKind.Shop)
                {
                    AddOffers(c, station);
                }
            }
        }

        /// <summary>Zum Laden gehört alles, was mit einem Preis in seinem Raum ausliegt.</summary>
        private static void AddOffers(FloorContext c, Station shop)
        {
            foreach (Pickup pickup in c.Floor.PickupList)
            {
                LevelRoom room = pickup.PriceCredits > 0 ? c.Floor.RoomAt(pickup.Pos) : null;
                if (room != null && room.Id == shop.Level.Room)
                {
                    shop.OfferList.Add(pickup.Id);
                }
            }
        }

        private static void AddElevator(FloorContext c)
        {
            c.Floor.Elevator.Pos = c.Floor.Level.Elevator.Position;
            c.Floor.Elevator.PropId = c.Floor.FindProp(c.Floor.Level.Elevator.Prop).Id;
        }

        private static Npc FindSpawn(FloorState floor, string key)
        {
            foreach (Npc npc in floor.NpcList)
            {
                if (npc.Origin.Key == key)
                {
                    return npc;
                }
            }

            throw new System.InvalidOperationException("Figur " + key + " fehlt auf der Karte " + floor.Level.Id + ".");
        }
    }
}
