using System;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft den Klon-Ausbruch: Ansage, Kette, Ansteckung, Grenzen und Ende. Kisten c sind hier Tanks.</summary>
    public sealed class OutbreakTests
    {
        private static readonly Lazy<ContentDb> Tanks = new Lazy<ContentDb>(LoadTanks);

        private static string Clone => Tanks.Value.Tuning.Outbreak.Clone;

        [Test]
        public void ABrokenTankAnnouncesACloneThatClimbsOutDazed()
        {
            TestWorld world = Lab("#A.....c.............#");
            OutbreakTuning tuning = world.Context.Tuning.Outbreak;
            world.Step(60);
            Assert.That(world.Floor.Outbreak.IsActive, Is.False, "Ein heiler Tank tut nichts.");
            Break(world, 0);
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Notice && e.Key == "outbreak.tank_broken"), Is.EqualTo(1));
            Assert.That(world.Floor.Outbreak.Hatching.Count, Is.EqualTo(1));
            world.Step((int)((tuning.HatchSeconds - 0.1f) * Sim.TickRate));
            Assert.That(CountClones(world), Is.Zero);
            Assert.That(world.StepUntil(() => CountClones(world) == 1, 0.3f), Is.True);

            Npc clone = world.Floor.Npcs.Single(npc => npc.Kind == Clone);
            Assert.That(clone.Status.Has(StatusKind.Stunned), Is.True);
            Assert.That(clone.MaxHealth, Is.EqualTo(clone.Enemy.Health), "Klone werden mit der Ebene nicht zäher.");
            Vec2 stood = clone.Pos;
            world.Step((int)((tuning.HatchStunSeconds - 0.2f) * Sim.TickRate));
            Assert.That(clone.Pos, Is.EqualTo(stood));
            clone.Facing = -Vec2.Right;
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.WindupStarted) > 0, 20f), Is.True, "Dann greift er an.");
        }

        [Test]
        public void OnlyTheFirstBreakCracksOneNeighbour()
        {
            TestWorld world = Lab("#A....c.c.c.........c#");
            OutbreakTuning tuning = world.Context.Tuning.Outbreak;
            Break(world, 1);
            world.Step((int)((tuning.ChainSeconds - 0.2f) * Sim.TickRate));
            Assert.That(world.Floor.Props.Count(prop => prop.Def.Id == tuning.Tank && prop.IsDestroyed), Is.EqualTo(1));
            Protect(world, tuning.ChainSeconds * 3f);
            Assert.That(world.Floor.Props.Count(prop => prop.Def.Id == tuning.Tank && prop.IsDestroyed), Is.EqualTo(2));
            Assert.That(world.CountEvents(SimEventKind.Spawned), Is.EqualTo(2));
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Notice && e.Key == "outbreak.tank_broken"), Is.EqualTo(1));
        }

        [Test]
        public void ATankFarAwayStaysWhole()
        {
            TestWorld world = Lab("#A....c.........c....#");
            Break(world, 0);
            Protect(world, world.Context.Tuning.Outbreak.ChainSeconds + 1f);
            Assert.That(world.Floor.Props[1].IsDestroyed, Is.False);
        }

        [Test]
        public void NeverMoreClonesThanAllowed()
        {
            TestWorld world = Lab("#A..c.c.c.c.c.c.c.c..#");
            int max = world.Context.Tuning.Outbreak.MaxClones;
            for (int i = 0; i < 8; i++)
            {
                PropDamageService.Break(world.Context, world.Floor.Props[i], world.Big.Id, SourceSide.Brother);
            }

            world.Step();
            Assert.That(world.Floor.Outbreak.Hatching.Count, Is.EqualTo(max));
            Protect(world, 10f);
            Assert.That(CountClones(world), Is.EqualTo(max));
        }

        [Test]
        public void WhoDiesNextToACloneRisesAndTheFloorKeepsALimit()
        {
            TestWorld world = Lab("#A...............u...#");
            Npc victim = world.Npc;
            Outbreak(world, victim.Pos + new Vec2(-40f, 0f));
            Kill(world, victim);
            Assert.That(CountClones(world), Is.EqualTo(2));
            Assert.That(world.Floor.Outbreak.Infections, Is.EqualTo(1));
            Npc risen = world.Floor.Npcs.Last();
            Assert.That(risen.Status.Has(StatusKind.Stunned), Is.True);
            Assert.That(world.Events.Any(e => e.SourceId == risen.Id && e.Key == "outbreak.infected"), Is.True);

            world.Floor.Outbreak.Infections = world.Context.Tuning.Outbreak.MaxInfections;
            Npc next = Spawner.Spawn(world.Context, TestContent.Dummy, new NpcOrigin(risen.Pos));
            world.Step();
            Kill(world, next);
            Assert.That(CountClones(world), Is.EqualTo(2));
        }

        [Test]
        public void RobotsClonesAndTheFarDeadStayDown()
        {
            TestWorld world = Lab("#A...............u...#");
            Npc far = world.Npc;
            Outbreak(world, far.Pos + new Vec2(-world.Context.Tuning.Outbreak.InfectionRadiusPx - 60f, 0f));
            Kill(world, far);
            Npc clone = world.Floor.Npcs.Single();
            Npc robot = Spawner.Spawn(world.Context, "elfbot", new NpcOrigin(clone.Pos + new Vec2(40f, 0f)));
            world.Step();
            Kill(world, robot);
            Assert.That(world.Floor.Outbreak.Infections, Is.Zero);
            Kill(world, clone);
            Assert.That(CountClones(world), Is.Zero);
        }

        [Test]
        public void TheOutbreakEndsWithTheLastCloneAndTheNextTankWarnsAgain()
        {
            TestWorld world = Lab("#A...c..............c#");
            OutbreakTuning tuning = world.Context.Tuning.Outbreak;
            Break(world, 0);
            Assert.That(world.StepUntil(() => CountClones(world) == 1, tuning.HatchSeconds + 1f), Is.True);
            Kill(world, world.Floor.Npcs.Single());
            Protect(world, tuning.WarningSeconds);
            Assert.That(world.Floor.Outbreak.IsActive, Is.False);
            Break(world, 1);
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Notice && e.Key == "outbreak.tank_broken"), Is.EqualTo(2));
        }

        [Test]
        public void EveryRealTankReleasesACloneWithRoomToStand()
        {
            foreach (string map in new[] { "e03_v01", "e08_v05", "e10_v02" })
            {
                OutbreakTuning tuning = TestContent.Real.Tuning.Outbreak;
                int number = TestContent.Real.Levels[map].Floor;
                var setup = new RunSetup(3, "tank", "runner", startFloor: number, level: map);
                GameSession session = GameSession.StartRun(TestContent.Real, setup);
                Prop tank = session.Floor.Props.First(prop => prop.Def.Id == tuning.Tank);
                PropDamageService.Break(session.Context, tank, 0, SourceSide.World);
                Npc clone = null;
                for (int i = 0; i < (tuning.HatchSeconds + 0.5f) * Sim.TickRate && clone == null; i++)
                {
                    session.Step(default);
                    clone = session.Floor.Npcs.FirstOrDefault(npc => npc.Kind == tuning.Clone);
                }

                Assert.That(clone, Is.Not.Null, map);
                float radius = MotionService.CollisionRadius(session.Context.Tuning, clone);
                Assert.That(Collision.IsFree(session.Floor, clone.Pos, radius - 1f), Is.True, map);
            }
        }

        private static TestWorld Lab(string row)
        {
            string wall = new string('#', row.Length);
            string empty = "#" + new string('.', row.Length - 2) + "#";
            return new TestWorld(new TestMap(wall, empty, empty, row, empty, empty, wall), content: Tanks.Value);
        }

        private static ContentDb LoadTanks()
        {
            MemoryContentSource source = TestContent.CreateSource();
            ContentLoadResult content = ContentLoader.Load(source.With("tuning/outbreak.json",
                source.ReadText("tuning/outbreak.json").Replace("\"lab_tank\"", "\"crate\"")));
            Assert.That(content.Problems.Format(), Is.Empty);
            return content.Db;
        }

        private static void Break(TestWorld world, int index)
        {
            PropDamageService.Damage(world.Context, world.Floor.Props[index], 1000f, world.Big.Id, SourceSide.Brother);
            world.Step();
        }

        private static void Outbreak(TestWorld world, Vec2 pos)
        {
            world.Step();
            world.Floor.Outbreak.IsActive = true;
            Spawner.Spawn(world.Context, Clone, new NpcOrigin(pos));
            world.Step();
            StatusService.Start(world.Context, world.Floor.Npcs.Last(), StatusKind.Stunned, 100f, 0, SourceSide.World);
        }

        private static void Kill(TestWorld world, Npc npc)
        {
            world.Hit(npc, 100000f);
            Assert.That(world.StepUntil(() => world.Floor.FindNpc(npc.Id) == null, 1f), Is.True);
        }

        private static void Protect(TestWorld world, float seconds)
        {
            for (int i = 0; i < seconds * Sim.TickRate; i++)
            {
                foreach (Player player in world.Floor.Players)
                {
                    player.InvulnerableLeft = 1f;
                }

                world.Step();
            }
        }

        private static int CountClones(TestWorld world)
        {
            return world.Floor.Npcs.Count(npc => npc.Kind == Clone && npc.IsStanding);
        }
    }
}
