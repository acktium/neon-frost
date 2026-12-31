using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft Verbrechen, Zeugen, Sterne, Streifen und dass die Fahndung mit der Ebene endet (W-36).</summary>
    public sealed class WantedTests
    {
        [Test]
        public void CrimesWithWitnessesGiveStarsAndUnseenOnesHardlyCount()
        {
            var seen = new EnemyArena(1);
            seen.Spawn("civilian", new Vec2(150f, 100f));
            Npc victim = seen.Spawn("civilian", new Vec2(150f, 0f));
            seen.Strike(victim, 100000f);
            var unseen = new EnemyArena(1);
            unseen.Strike(unseen.Spawn("civilian", new Vec2(150f, 0f)), 100000f);
            Assert.That(seen.World.CountEvents(SimEventKind.Crime), Is.EqualTo(1));
            Assert.That(seen.World.Context.Run.Wanted.Heat, Is.EqualTo(seen.World.Context.Tuning.Wanted.KillHeat));
            Assert.That(unseen.World.Context.Run.Wanted.Heat, Is.LessThan(seen.World.Context.Run.Wanted.Heat));
        }

        [Test]
        public void TheSameVictimCountsOnceAndEnemiesNever()
        {
            var arena = new EnemyArena(1);
            Npc victim = arena.Spawn("civilian", new Vec2(150f, 0f));
            arena.Strike(victim, 1f);
            float heat = arena.World.Context.Run.Wanted.Heat;
            arena.Strike(victim, 1f);
            Assert.That(arena.World.Context.Run.Wanted.Heat, Is.EqualTo(heat));
            arena.Strike(arena.Spawn("zombie", new Vec2(200f, 200f)), 100000f);
            arena.Strike(arena.Spawn("thug", new Vec2(200f, -200f)), 100000f);
            Assert.That(arena.World.Context.Run.Wanted.Heat, Is.EqualTo(heat));
        }

        [Test]
        public void StarsMakeThePoliceHostileBringAnAnnouncedPatrolAndFadeAway()
        {
            var arena = new EnemyArena(1, isOutdoor: true);
            MakeWanted(arena, 5f);
            WantedState wanted = arena.World.Context.Run.Wanted;
            WantedTuning tuning = arena.World.Context.Tuning.Wanted;
            Assert.That(wanted.Stars, Is.EqualTo(2));
            Npc cop = arena.Spawn("cop", new Vec2(200f, 0f));
            Assert.That(FactionRules.IsHostileToBrothers(arena.World.Context, cop), Is.True);
            arena.World.Hit(cop, 100000f);
            arena.Big.Ability.CloakLeft = 10000f;
            arena.World.Small.Ability.CloakLeft = 10000f;
            int most = 0;
            Assert.That(arena.World.StepUntil(() =>
            {
                most = System.Math.Max(most, arena.Floor.Npcs.Count(npc => npc.Faction == Faction.Law));
                return wanted.Stars == 0;
            }, 400f), Is.True, "Wer sich versteckt, wird die Sterne los.");
            Assert.That(most, Is.LessThanOrEqualTo(tuning.MaxActivePolice));
            Assert.That(arena.World.Events.Where(happened => happened.Kind == SimEventKind.WantedChanged
                ).Select(happened => (int)happened.Amount),
                Is.EqualTo(new[] { 2, 1, 0 }));
            Assert.That(arena.Floor.Npcs.Any(npc => FactionRules.IsHostileToBrothers(arena.World.Context, npc)), Is.False);
        }

        /// <summary>Ein Boss hat keinen Verhaltensbaustein; wer Zeugen zählt, muss damit umgehen können.</summary>
        [TestCase("krampus", 6)]
        [TestCase("nikolaus", 10)]
        public void ACrimeNextToABossIsJudgedLikeAnyOther(string boss, int floor)
        {
            var arena = new EnemyArena(floor);
            arena.Spawn(boss, new Vec2(300f, 0f));
            Npc civilian = arena.Spawn("civilian", new Vec2(120f, 0f));
            arena.Strike(civilian, 100000f);
            Assert.That(arena.World.StepUntil(() => !civilian.IsStanding, 1f), Is.True);
            Assert.That(arena.World.StepUntil(() => arena.World.Context.Run.Wanted.Heat > 0f, 1f), Is.True);
        }

        [Test]
        public void APatrolIsAnnouncedArrivesFarAwayAndLeavesWhenItIsOver()
        {
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++)
            {
                rows[y] = y == 0 || y == rows.Length - 1 ? new string('#', 34) : "#............" + (y == 11 ? "."
                    : "#") + new string('.', 19) + "#";
            }

            rows[2] = "#.A" + rows[2].Substring(3);
            var world = new TestWorld(new TestMap(rows) { IsOutdoor = true }, floor: 4);
            world.Step();
            WantedService.ReportCrime(world.Context, "kill", world.Big.Id, 0, world.Big.Pos);
            world.Context.Run.Wanted.Heat = world.Context.Tuning.Wanted.StarHeat[1];
            WantedService.ReportCrime(world.Context, "theft", world.Big.Id, 0, world.Big.Pos);
            Assert.That(world.StepUntil(() => world.Floor.Police.IsPatrolComing, 20f), Is.True);
            Assert.That(world.Floor.Npcs, Is.Empty);
            Assert.That(Vec2.Distance(world.Floor.Police.PatrolPos, world.Big.Pos), Is.GreaterThan(400f));
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Spawned) > 0, 20f), Is.True);
            world.Step();
            Assert.That(world.Floor.Npcs.Count, Is.EqualTo(3));
            Assert.That(world.Floor.Npcs.Count(npc => npc.Kind == "swat"), Is.EqualTo(1));
        }

        [Test]
        public void TheHuntEndsWithTheFloor()
        {
            GameSession session = GameSession.StartRun(TestContent.Db, new RunSetup(1, TestContent.Class, TestContent.Class));
            session.Step(default);
            session.Run.Wanted.Heat = 6f;
            session.Run.Wanted.Stars = 2;
            session.Run.Wanted.ChaseLeft = 50f;
            session.Step(default);
            Assert.That(session.Run.Wanted.Stars, Is.EqualTo(2));
            session.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
            Assert.That(session.Execute(RunCommand.FinishRest()).IsDone, Is.True);
            session.Step(default);
            Assert.That(session.Floor.Number, Is.EqualTo(2));
            Assert.That(session.Run.Wanted.Stars, Is.EqualTo(0));
            Assert.That(session.Run.Wanted.Heat, Is.EqualTo(0f));
            Assert.That(session.Context.Events.Any(happened => happened.Kind == SimEventKind.WantedChanged), Is.False);
        }

        private static void MakeWanted(EnemyArena arena, float heat)
        {
            arena.Spawn("civilian", new Vec2(100f, 150f));
            arena.World.Context.Run.Wanted.Heat = heat;
            // Die Meldung geschieht im Schritt, wie im Spiel.
            arena.Strike(arena.Floor.Npcs[0], 1f);
        }
    }
}
