using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Stellt Aufträge, Stationen und Dinge in eine kleine Testebene, wie es sonst die Karte täte.</summary>
    internal static class RunWorlds
    {
        public static readonly PlayerCommand HoldUse = Inputs.Press(Buttons.Interact);

        /// <summary>Leerer Raum mit beiden Brüdern; 1 ist frei in der Nähe von Kai, 2 weit weg, E der Aufzug.</summary>
        public static TestWorld Room(int floor = 1)
        {
            return new TestWorld(new TestMap(
                "####################",
                "#..................#",
                "#.A1............2..#",
                "#..................#",
                "#.B..............E.#",
                "#..................#",
                "####################"), floor: floor);
        }

        public static Objective AddObjective(TestWorld world, string id, params int[] targets)
        {
            var objective = new Objective(world.Floor.NextId(), world.Context.Content.Objectives[id]);
            objective.TargetList.AddRange(targets);
            world.Floor.ObjectiveList.Add(objective);
            world.Context.Blocks.Goal(id).Prepare(world.Context, objective);
            return objective;
        }

        public static Prop AddProp(TestWorld world, string id, Vec2 pos)
        {
            FieldReader r = Read("{ \"id\": \"t" + id + world.Floor.PropList.Count + "\", \"kind\": \"" + id + "\", "
                + At(pos) + ", \"rotationDeg\": 0, \"variant\": 0 }", out ContentReadContext context);
            var prop = new Prop(world.Floor.NextId(), new LevelProp(r), world.Context.Content.Props[id]);
            r.Finish();
            Assert.That(context.Problems.Format(), Is.Empty);
            prop.Health = prop.Def.Health;
            world.Floor.PropList.Add(prop);
            return prop;
        }

        public static Npc AddNpc(TestWorld world, string kind, Vec2 pos, SpawnRole role = SpawnRole.None)
        {
            Npc npc = Spawner.Spawn(world.Context, kind, new NpcOrigin(pos, role));
            world.Floor.NewNpcs.Remove(npc);
            world.Floor.NpcList.Add(npc);
            return npc;
        }

        /// <param name="slot">Platz für ausliegende Ware; null ohne.</param>
        public static Station AddStation(TestWorld world, string kind, Npc npc, params Vec2[] slots)
        {
            var points = new List<string>();
            foreach (Vec2 slot in slots)
            {
                points.Add("[" + (int)slot.X + ", " + (int)slot.Y + "]");
            }

            FieldReader r = Read("{ \"kind\": \"" + kind + "\", " + At(npc.Pos) + ", \"offerSlotsPx\": ["
                + string.Join(", ", points) + "] }", out ContentReadContext context);
            var station = new Station(world.Floor.NextId(), new LevelStation(r)) { NpcId = npc.Id };
            Assert.That(context.Problems.Format(), Is.Empty);
            world.Floor.Stations.StationList.Add(station);
            return station;
        }

        /// <summary>Kai drückt einmal die Aktionstaste und lässt wieder los.</summary>
        public static void Use(TestWorld world)
        {
            world.Step(1, HoldUse);
            world.Step(1);
        }

        /// <summary>Alle Brüder liegen sofort.</summary>
        public static void KnockDownAll(TestWorld world)
        {
            foreach (Player player in world.Floor.Players)
            {
                player.InvulnerableLeft = 0f;
                world.Hit(player, 100000f);
            }
        }

        private static string At(Vec2 pos)
        {
            return "\"xPx\": " + (int)pos.X + ", \"yPx\": " + (int)pos.Y;
        }

        private static FieldReader Read(string json, out ContentReadContext context)
        {
            context = new ContentReadContext();
            return ContentFile.Open(new MemoryContentSource().With("test.json", json), "test.json", "Test", context);
        }
    }
}
