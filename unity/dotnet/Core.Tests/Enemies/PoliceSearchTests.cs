using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft, dass die Polizei nur weiß, was sie sieht oder was Zeugen melden, und wie Verbrechen gezählt werden.</summary>
    public sealed class PoliceSearchTests
    {
        [Test]
        public void HiddenBrothersAreSearchedAtTheScenePlusTimeRunsOut()
        {
            var arena = new EnemyArena(1, isOutdoor: true);
            FloorContext c = arena.World.Context;
            WantedState wanted = c.Run.Wanted;
            wanted.Heat = 5f;
            arena.Spawn("civilian", new Vec2(100f, 150f));
            Vec2 scene = arena.Floor.Npcs[0].Pos;
            arena.Strike(arena.Floor.Npcs[0], 1f);
            Assert.That(wanted.Stars, Is.GreaterThan(0));
            Assert.That(wanted.KnownLeft, Is.EqualTo(c.Tuning.Wanted.CrimeSceneSeconds).Within(0.1f));
            Assert.That(Vec2.Distance(arena.Floor.Police.SearchPos, scene), Is.LessThan(5f));
            MotionService.Teleport(arena.Big, arena.Big.Pos + new Vec2(-300f, 0f));
            arena.World.Step(30);
            Assert.That(Vec2.Distance(arena.Floor.Police.SearchPos, scene), Is.LessThan(5f), "Niemand hat sie seither gesehen.");
        }

        [Test]
        public void ACopWhoSeesABrotherReportsHimAndKeepsTheHuntAlive()
        {
            var arena = new EnemyArena(1, isCoop: false);
            WantedState wanted = arena.World.Context.Run.Wanted;
            WantedTuning tuning = arena.World.Context.Tuning.Wanted;
            wanted.Stars = 1;
            wanted.Heat = tuning.StarHeat[0];
            wanted.ChaseLeft = 5f;
            arena.Spawn("cop", new Vec2(200f, 0f));
            arena.World.Step();
            Assert.That(arena.Floor.Police.IsSeeingBrothers, Is.True);
            Assert.That(arena.Floor.Police.SearchPos, Is.EqualTo(arena.Big.Pos));
            Assert.That(wanted.KnownLeft, Is.EqualTo(tuning.KnownSeconds + tuning.KnownSecondsPerStar).Within(0.1f));
            Assert.That(wanted.ChaseLeft, Is.GreaterThan(5f));
            arena.Big.Ability.CloakLeft = 100f;
            arena.World.Step(2);
            Assert.That(arena.Floor.Police.IsSeeingBrothers, Is.False);
        }

        [Test]
        public void PatrolsKeepSearchingAroundTheLastKnownPlace()
        {
            var arena = new EnemyArena(1, isCoop: false);
            FloorContext c = arena.World.Context;
            c.Run.Wanted.Stars = 1;
            c.Run.Wanted.ChaseLeft = 60f;
            arena.Big.Ability.CloakLeft = 100f;
            Npc cop = arena.Spawn("cop", new Vec2(-250f, 0f));
            Vec2 scene = arena.Big.Pos + new Vec2(250f, 200f);
            PoliceKnowledge.Remember(c, scene, 10f);
            cop.Brain.Mood = NpcMood.Calm;
            arena.World.Step();
            Assert.That(cop.Brain.Mood, Is.EqualTo(NpcMood.Search));
            Assert.That(arena.World.StepUntil(() => Vec2.Distance(cop.Pos, scene) < c.Tuning.Wanted.PatrolScatterPx * 1.5f, 20f),
                Is.True);
            PoliceKnowledge.Forget(c);
            Assert.That(PoliceKnowledge.SearchPos(c), Is.EqualTo(c.Map.Bounds.Center), "Ohne Meldung nie der Ort der Brüder.");
        }

        [Test]
        public void EndingTheHuntClearsEverything()
        {
            var arena = new EnemyArena(1, isCoop: false);
            FloorContext c = arena.World.Context;
            c.Run.Wanted.Stars = 2;
            c.Run.Wanted.Heat = 6f;
            c.Run.Wanted.ChaseLeft = 40f;
            c.Floor.Police.IsPatrolComing = true;
            PoliceKnowledge.Remember(c, arena.Big.Pos, 10f);
            Npc cop = arena.Spawn("cop", new Vec2(200f, 0f));
            arena.World.MakeFight(cop, arena.Big);
            AlarmPolice.EndHunt(c, arena.Big.Id, cop.Id);
            Assert.That(c.Run.Wanted.Stars + c.Run.Wanted.Heat + c.Run.Wanted.ChaseLeft + c.Run.Wanted.KnownLeft, Is.EqualTo(0f));
            Assert.That(c.Floor.Police.IsPatrolComing || c.Floor.Police.HasSearchPos, Is.False);
            Assert.That(cop.Brain.Mood, Is.Not.EqualTo(NpcMood.Combat), "Auch wer gerade kämpft, hört auf.");
        }

        [Test]
        public void EveryVictimHasItsOwnClockAndEveryCrimeRenewsTheHunt()
        {
            var arena = new EnemyArena(1, isCoop: false);
            WantedState wanted = arena.World.Context.Run.Wanted;
            Npc first = arena.Spawn("civilian", new Vec2(150f, 0f));
            Npc second = arena.Spawn("civilian", new Vec2(150f, 120f));
            arena.Strike(first, 1f);
            arena.Strike(second, 1f);
            float heat = wanted.Heat;
            arena.Strike(first, 1f);
            Assert.That(wanted.Heat, Is.EqualTo(heat), "Abwechselnd geschlagen zählt trotzdem jeder nur einmal.");
            wanted.Stars = 1;
            wanted.Heat = arena.World.Context.Tuning.Wanted.StarHeat[0];
            wanted.ChaseLeft = 3f;
            WantedService.ReportCrime(arena.World.Context, AlarmCrimes.Theft, arena.Big.Id, 0, arena.Big.Pos);
            Assert.That(wanted.ChaseLeft, Is.GreaterThan(30f));
        }

        [Test]
        public void ACopReportsHimselfButNobodyKnowsWhere()
        {
            var arena = new EnemyArena(1, isCoop: false);
            WantedTuning tuning = arena.World.Context.Tuning.Wanted;
            Npc cop = arena.Spawn("cop", new Vec2(150f, 0f));
            cop.Facing = Vec2.Right;
            WantedService.ReportCrime(arena.World.Context, "hit", arena.Big.Id, cop.Id, cop.Pos);
            Assert.That(arena.World.Context.Run.Wanted.Heat, Is.GreaterThanOrEqualTo(tuning.HitHeat + tuning.PoliceHitExtraHeat));
        }

        [Test]
        public void AnUnknownCrimeIsAProgrammingError()
        {
            var arena = new EnemyArena(1, isCoop: false);
            Assert.That(() => WantedService.ReportCrime(arena.World.Context, "atm", arena.Big.Id, 0, arena.Big.Pos),
                Throws.ArgumentException);
        }

        [Test]
        public void IndoorsNoPatrolIsCalled()
        {
            var arena = new EnemyArena(1, isCoop: false);
            arena.World.Context.Run.Wanted.Stars = 2;
            arena.World.Context.Run.Wanted.ChaseLeft = 300f;
            Assert.That(arena.World.StepUntil(() => arena.Floor.Police.IsPatrolComing, 40f), Is.False);
        }
    }
}
