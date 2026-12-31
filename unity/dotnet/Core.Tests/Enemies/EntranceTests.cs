using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft Auftritte: einmal je Figur, nacheinander, Stillstand, Abbruch durch Treffer, Tote, neue Ebenen.</summary>
    public sealed class EntranceTests
    {
        private static EntranceTuning Tuning => TestContent.Real.Tuning.Entrances;

        private static Npc Psycho(EnemyArena arena, Vec2 offset)
        {
            Npc npc = arena.Spawn("thug", offset, SpawnRole.Psycho);
            npc.Faction = Faction.Psycho;
            return npc;
        }

        [TestCase(2)]
        [TestCase(9)]
        public void APsychoEntersOnceStandsStillAndThenFights(int floor)
        {
            var arena = new EnemyArena(floor);
            Npc psycho = Psycho(arena, new Vec2(200f, 0f));
            EntranceState entrance = arena.Floor.Entrance;
            Assert.That(arena.World.StepUntil(() => entrance.IsActive, 1f), Is.True);
            Assert.That(entrance.ActorId, Is.EqualTo(psycho.Id));
            Assert.That(entrance.Role, Is.EqualTo(EntranceRole.Psycho));
            Assert.That(arena.Floor.IsPsychoAnnounced, Is.True, "Das Schild ersetzt die Warnmeldung.");
            Vec2 spot = psycho.Pos;
            arena.Fight(Tuning.PsychoSeconds * 0.9f);
            Assert.That(Vec2.Distance(psycho.Pos, spot), Is.LessThan(1f));
            Assert.That(arena.CountWindups, Is.Zero);
            arena.Fight(12f);
            Assert.That(arena.CountWindups, Is.GreaterThan(0));
            Assert.That(entrance.ShownList, Is.EqualTo(new[] { psycho.Id }));
            Assert.That(arena.World.Events.Any(happened => happened.Key == "notices.psycho_near"), Is.False);
        }

        [Test]
        public void AHitEndsTheHoldButNotTheSign()
        {
            var arena = new EnemyArena(4);
            Npc psycho = Psycho(arena, new Vec2(260f, 0f));
            EntranceState entrance = arena.Floor.Entrance;
            Assert.That(arena.World.StepUntil(() => entrance.IsHolding, 1f), Is.True);
            arena.World.Step(5);
            arena.Strike(psycho, 20f);
            Assert.That(arena.World.StepUntil(() => !entrance.IsHolding, 0.3f), Is.True);
            Assert.That(entrance.ActorId, Is.EqualTo(psycho.Id));
        }

        [Test]
        public void TheyWaitForEachOtherAndTheDeadAreSkipped()
        {
            var arena = new EnemyArena(6);
            Npc first = Psycho(arena, new Vec2(200f, 0f));
            Npc second = Psycho(arena, new Vec2(0f, 200f));
            Npc third = Psycho(arena, new Vec2(-200f, 0f));
            EntranceState entrance = arena.Floor.Entrance;
            Assert.That(arena.World.StepUntil(() => entrance.ActorId == first.Id, 1f), Is.True);
            arena.Strike(second, 100000f);
            Assert.That(arena.World.StepUntil(() => !second.IsStanding, 1f), Is.True);
            for (int i = 0; i < 20 * Sim.TickRate && !entrance.ShownList.Contains(third.Id); i++)
            {
                arena.Fight(1f / Sim.TickRate);
            }

            Assert.That(entrance.ShownList, Is.EqualTo(new[] { first.Id, third.Id }));
        }

        [Test]
        public void ADyingActorFreesThePlaceAtOnce()
        {
            var arena = new EnemyArena(3);
            Npc psycho = Psycho(arena, new Vec2(200f, 0f));
            EntranceState entrance = arena.Floor.Entrance;
            Assert.That(arena.World.StepUntil(() => entrance.IsActive, 1f), Is.True);
            arena.Strike(psycho, 100000f);
            Assert.That(arena.World.StepUntil(() => !entrance.IsActive, 0.5f), Is.True);
        }

        [TestCase("krampus", 6)]
        [TestCase("nikolaus", 10)]
        public void ABossEntersWhenHeWakesAndAnswersARollAnyway(string kind, int floor)
        {
            var arena = new EnemyArena(floor);
            Npc boss = arena.Spawn(kind, new Vec2(260f, 0f));
            EntranceState entrance = arena.Floor.Entrance;
            Assert.That(arena.World.StepUntil(() => entrance.IsActive, 2f), Is.True);
            Assert.That(boss.BossFight.IsAwake, Is.True);
            Assert.That(entrance.Role, Is.EqualTo(EntranceRole.Boss));
            Assert.That(entrance.Total, Is.EqualTo(Tuning.BossSeconds));
            arena.Fight(Tuning.BossSeconds * 0.9f);
            Assert.That(arena.CountWindups, Is.Zero);
            boss.BossFight.IsAnswerDue = true;
            arena.World.Step(2);
            Assert.That(entrance.IsHolding, Is.False);
        }

        [Test]
        public void OnlyWantedBrothersMeetTheSwatEliteAndPlainSwatNeverEnters()
        {
            var arena = new EnemyArena(8);
            arena.World.Context.Run.Wanted.Stars = 3;
            arena.World.Context.Run.Wanted.ChaseLeft = 60f;
            arena.Spawn("swat", new Vec2(200f, 0f));
            arena.Fight(2f);
            Assert.That(arena.Floor.Entrance.ShownList, Is.Empty);
            Npc elite = arena.Spawn("swat", new Vec2(-200f, 0f));
            elite.AffixList.Add(TestContent.Real.Affixes.All.First().Id);
            Assert.That(arena.World.StepUntil(() => arena.Floor.Entrance.ActorId == elite.Id, 2f), Is.True);
            Assert.That(arena.Floor.Entrance.Role, Is.EqualTo(EntranceRole.Elite));
        }

        [Test]
        public void WhoStandsInAnotherRoomDoesNotGiveHimselfAway()
        {
            var rows = new[] { "####################", "#.......D..........#", "#.A.....#........B.#", "#.......#..........#",
                "####################" };
            var world = new TestWorld(new TestMap(rows) { RestrictedTiles = "1, 1, 7, 3" }, floor: 5);
            Npc psycho = Spawner.Spawn(world.Context, "thug", new NpcOrigin(new Vec2(200f, 120f), SpawnRole.Psycho));
            psycho.Faction = Faction.Psycho;
            world.Big.Pos = new Vec2(600f, 100f);
            world.Step(60);
            Assert.That(world.Floor.RoomAt(psycho.Pos), Is.Not.Null);
            Assert.That(world.Floor.Entrance.ShownList, Is.Empty);
        }

        [Test]
        public void ANewFloorStartsWithoutAnyoneWaiting()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(5, "tank", "runner", startFloor: 2));
            FloorState old = session.Floor;
            old.Entrance.ActorId = old.NpcList[0].Id;
            old.Entrance.Left = old.Entrance.Total = 100f;
            GameSession next = GameSession.StartRun(TestContent.Real, new RunSetup(5, "tank", "runner", startFloor: 3));
            Assert.That(next.Floor.Entrance, Is.Not.SameAs(old.Entrance));
            Assert.That(next.Floor.Entrance.IsActive, Is.False);
        }
    }
}
