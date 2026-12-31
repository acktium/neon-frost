using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft Sehen, Hören, Verdacht, Suche und wer wen bekämpft.</summary>
    public sealed class PerceptionTests
    {
        [Test]
        public void SightNeedsConeRangeAndAFreeLine()
        {
            var world = new TestWorld("################", "#A.....s.......#", "#..............#", "################");
            FloorContext c = world.Context;
            world.Npc.Facing = -Vec2.Right;
            Assert.That(PerceptionSystem.CanSee(c, world.Npc, world.Big), Is.True);
            world.Npc.Facing = Vec2.Right;
            Assert.That(PerceptionSystem.CanSee(c, world.Npc, world.Big), Is.False, "im Rücken");
            MotionService.Teleport(world.Big, world.Npc.Pos - new Vec2(c.Tuning.Stealth.CloseSightPx - 5f, 0f));
            Assert.That(PerceptionSystem.CanSee(c, world.Npc, world.Big), Is.True, "ganz nah bemerkt man jeden");

            var walled = new TestWorld("################", "#A...#.s.......#", "#....#.........#", "################");
            walled.Npc.Facing = -Vec2.Right;
            Assert.That(PerceptionSystem.CanSee(walled.Context, walled.Npc, walled.Big), Is.False, "hinter der Wand");
        }

        [Test]
        public void SneakingCloakAndStormHide()
        {
            var world = new TestWorld(new TestMap("################", "#A......s......#", "#..............#", "################")
            {
                Weather = TestMap.OpenSky
            });
            FloorContext c = world.Context;
            world.Npc.Facing = -Vec2.Right;
            float distance = Vec2.Distance(world.Npc.Pos, world.Big.Pos);
            world.Npc.SightPx = distance + 5f;
            Assert.That(PerceptionSystem.CanSee(c, world.Npc, world.Big), Is.True);
            world.Big.Motion.IsSneaking = true;
            Assert.That(PerceptionSystem.CanSee(c, world.Npc, world.Big), Is.False);
            world.Big.Motion.IsSneaking = false;
            world.Big.Ability.CloakLeft = 1f;
            Assert.That(PerceptionSystem.CanSee(c, world.Npc, world.Big), Is.False);
            world.Big.Ability.CloakLeft = 0f;
            world.Floor.Weather.Storm = 1f;
            Assert.That(PerceptionSystem.CanSee(c, world.Npc, world.Big), Is.False);
        }

        [Test]
        public void SuspicionGrowsStaresFadesAndNeverAttacksBeforeDetection()
        {
            var world = new TestWorld("################", "#A......s......#", "#..............#", "################");
            world.Npc.Facing = (world.Big.Pos - world.Npc.Pos).Normalized.Rotate(0.9f);
            Vec2 facing = world.Npc.Facing;
            Assert.That(world.StepUntil(() => world.Npc.Brain.Suspicion > world.Context.Tuning.Stealth.StareAtSuspicion + 0.1f, 4f),
                Is.True);
            Assert.That(world.Npc.Brain.Mood, Is.EqualTo(NpcMood.Calm));
            Assert.That(world.CountEvents(SimEventKind.Spotted), Is.EqualTo(0));
            Vec2 toBrother = (world.Big.Pos - world.Npc.Pos).Normalized;
            Assert.That(Vec2.Dot(world.Npc.Facing, toBrother), Is.GreaterThan(Vec2.Dot(facing, toBrother)), "sieht hin");
            world.Big.Ability.CloakLeft = 100f;
            Assert.That(world.StepUntil(() => world.Npc.Brain.Suspicion <= 0f, 3f), Is.True);
            Assert.That(world.CountEvents(SimEventKind.WindupStarted), Is.EqualTo(0));
        }

        [TestCase(1)]
        [TestCase(9)]
        public void AGuardWarnsTheTrespasserBeforeShePursuesHim(int floor)
        {
            var arena = new EnemyArena(floor, isCoop: false, isRestricted: true);
            Npc guard = arena.Spawn("guard", new Vec2(260f, 0f));
            Assert.That(arena.World.StepUntil(() => WarningsOf(arena) == 1, 4f), Is.True);
            Assert.That(guard.Brain.Mood, Is.EqualTo(NpcMood.Calm));
            Assert.That(guard.Brain.Suspicion, Is.InRange(arena.World.Context.Tuning.Stealth.RestrictedWarnAtSuspicion, 0.99f));
            arena.Fight(3f);
            Assert.That(WarningsOf(arena), Is.EqualTo(1));
        }

        private static int WarningsOf(EnemyArena arena)
        {
            return arena.World.Events.Count(happened => happened.Key == Brains.Barks.RestrictedWarning);
        }

        [Test]
        public void SneakingTakesLongerToBeDetected()
        {
            var world = new TestWorld("################", "#A...s.........#", "#..............#", "################");
            float walking = PerceptionSight.DetectSeconds(world.Context, world.Npc, world.Big);
            world.Big.Motion.IsSneaking = true;
            Assert.That(PerceptionSight.DetectSeconds(world.Context, world.Npc, world.Big), Is.GreaterThan(walking));
        }

        [Test]
        public void LoudNoiseIsSearchedQuietOnlyTurnsTheHeadAndWallsMuffle()
        {
            var world = new TestWorld("################", "#1.....s.......#", "#..............#", "#######.########", "A");
            NoiseService.Make(world.Context, world.Spot('1'), 500f, 0, isLoud: false);
            world.Step();
            Assert.That(world.Npc.Brain.Mood, Is.EqualTo(NpcMood.Calm));
            Assert.That(world.Npc.Facing.X, Is.LessThan(-0.9f));
            NoiseService.Make(world.Context, world.Spot('1'), 500f, 0);
            world.Step();
            Assert.That(world.Npc.Brain.Mood, Is.EqualTo(NpcMood.Search));
            Assert.That(world.StepUntil(() => Vec2.Distance(world.Npc.Pos, world.Spot('1')) < 40f, 6f), Is.True, "geht nachsehen");
            Assert.That(world.StepUntil(() => world.Npc.Brain.Mood == NpcMood.Calm, 25f), Is.True, "gibt die Suche auf");

            var walled = new TestWorld("################", "#1...#.s.......#", "#....#.........#", "################", "A");
            float distance = Vec2.Distance(walled.Spot('1'), walled.Npc.Pos);
            NoiseService.Make(walled.Context, walled.Spot('1'), distance + 20f, 0);
            walled.Step();
            Assert.That(walled.Npc.Brain.Mood, Is.EqualTo(NpcMood.Calm), "die Wand dämpft");
        }

        [Test]
        public void LosingSightEndsInASearchAndThenInPeace()
        {
            var world = new TestWorld("################", "#A.....s.......#", "#..............#", "################");
            world.MakeFight(world.Npc, world.Big);
            world.Big.Ability.CloakLeft = 1000f;
            MotionService.Teleport(world.Big, world.Big.Pos + new Vec2(0f, 48f));
            MotionService.Teleport(world.Npc, new Vec2(650f, 72f));
            Assert.That(world.StepUntil(() => world.Npc.Brain.Mood == NpcMood.Search, 30f), Is.True);
            MotionService.Teleport(world.Npc, new Vec2(650f, 72f));
            Assert.That(world.StepUntil(() => world.Npc.Brain.Mood == NpcMood.Calm, 40f), Is.True);
        }

        [Test]
        public void SidesFightWhomTheRulesSay()
        {
            var arena = new EnemyArena(1);
            FloorContext c = arena.World.Context;
            Npc gang = arena.Spawn("thug", new Vec2(200f, 0f));
            Npc cop = arena.Spawn("cop", new Vec2(230f, 90f));
            Npc guard = arena.Spawn("guard", new Vec2(-200f, 150f));
            Npc civilian = arena.Spawn("civilian", new Vec2(-200f, -200f));
            Npc zombie = arena.Spawn("zombie", new Vec2(300f, -200f));
            Assert.That(FactionRules.IsHostileTo(c, gang, cop) && FactionRules.IsHostileTo(c, guard, gang), Is.True);
            Assert.That(FactionRules.IsHostileTo(c, cop, guard) || FactionRules.IsHostileTo(c, gang, civilian), Is.False);
            Assert.That(FactionRules.IsHostileTo(c, zombie, civilian) && FactionRules.IsHostileTo(c, cop, zombie), Is.True);
            Assert.That(FactionRules.IsHostileTo(c, civilian, zombie), Is.False);
            Assert.That(FactionRules.IsHostileToBrothers(c, zombie), Is.True);
            Assert.That(new[] { gang, cop, guard, civilian }.Any(npc => FactionRules.IsHostileToBrothers(c, npc)), Is.False,
                "Auf Ebene 1 brauchen alle anderen einen Anlass.");
            gang.AllyLeft = 10f;
            Assert.That(FactionRules.IsHostileTo(c, gang, zombie) && FactionRules.IsHostileTo(c, zombie, gang), Is.True);
            Assert.That(FactionRules.IsHostileTo(c, gang, cop), Is.False, "Verbündete lassen Friedliche in Ruhe.");
        }

        [Test]
        public void GangAndPoliceFightEachOtherWithoutHurtingTheBrothers()
        {
            var arena = new EnemyArena(1);
            Npc gang = arena.Spawn("gunner", new Vec2(100f, 200f));
            Npc cop = arena.Spawn("cop", new Vec2(330f, 200f));
            gang.Facing = Vec2.Right;
            arena.Fight(12f);
            Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.Hit
                && (happened.TargetId == gang.Id || happened.TargetId == cop.Id)), Is.True);
            Assert.That(arena.World.CountEvents(SimEventKind.WantedChanged), Is.EqualTo(0));
        }

        [Test]
        public void AFarAwayFigureRests()
        {
            var world = new TestWorld(new TestMap("#" + new string('.', 40) + "#", "#A" + new string('.', 36) + "s..#",
                "#" + new string('.', 40) + "#"));
            NoiseService.Make(world.Context, world.Big.Pos, 5000f, 0);
            Vec2 pos = world.Npc.Pos;
            world.Step(120);
            Assert.That(world.Npc.Pos, Is.EqualTo(pos));
            Assert.That(world.Npc.Brain.Mood, Is.EqualTo(NpcMood.Calm));
        }
    }
}
