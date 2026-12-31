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
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Zeugen, Suche und Herausziehen: Wer ungesehen einsteigt, ist sicher; wer gesehen wird, nicht.</summary>
    public sealed class HideoutHuntTests
    {
        private static readonly HideoutTuning Tuning = TestContent.Db.Tuning.Hideout;

        [Test]
        public void AWitnessComesAndPullsHimOut()
        {
            TestWorld world = RunWorlds.Room();
            Npc foe = Foe(world, new Vec2(260f, 0f), looksAtHim: true);
            Enter(world);
            Assert.That(world.Big.Hideout.Witnesses, Is.EqualTo(new[] { foe.Id }));
            Assert.That(world.Big.Hideout.KnownLeft, Is.GreaterThan(0f));
            Assert.That(foe.Brain.Mood, Is.EqualTo(NpcMood.Search));
            Assert.That(world.StepUntil(() => world.Big.Hideout.OpenSeconds > 0f, 8f), Is.True, "Er kommt.");
            world.Step(10);
            Vec2 stands = foe.Pos;
            world.Step(30);
            Assert.That(Vec2.Distance(foe.Pos, stands), Is.LessThan(1f), "Er bleibt davor stehen.");
            Assert.That(world.StepUntil(() => !world.Big.IsHidden, Tuning.OpenSeconds + 0.1f), Is.True);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Stunned));
            Assert.That(world.Big.InvulnerableLeft, Is.GreaterThan(0f));
            Assert.That(foe.Brain.Mood, Is.EqualTo(NpcMood.Combat));
            Assert.That(foe.Brain.TargetId, Is.EqualTo(world.Big.Id));
            Assert.That(Has(world, "notices.hideout_opened"), Is.True);
        }

        [Test]
        public void HeCanSlipOutBeforeTheyArrive()
        {
            TestWorld world = RunWorlds.Room();
            Foe(world, new Vec2(380f, 0f), looksAtHim: true);
            Enter(world);
            HideoutTests.Climb(world);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
            Assert.That(Has(world, "notices.hideout_opened"), Is.False);
        }

        [Test]
        public void UnseenHeIsSafeEvenFromSomeoneChasingHim()
        {
            TestWorld world = RunWorlds.Room();
            Npc foe = Foe(world, new Vec2(400f, 0f), looksAtHim: false);
            world.MakeFight(foe, world.Big);
            foe.Facing = Vec2.Right;
            foe.Brain.SecondsSinceSeen = 1f;
            StatusService.Start(world.Context, foe, StatusKind.Asleep, 2f, 0, SourceSide.World);
            Enter(world);
            Assert.That(world.Big.Hideout.KnownLeft, Is.Zero);
            Assert.That(world.StepUntil(() => foe.Brain.Mood != NpcMood.Combat, 4f), Is.True, "Ohne Ziel lässt er ab.");
            Assert.That(PerceptionSight.CanSee(world.Context, foe, world.Big), Is.False);
        }

        [Test]
        public void ASearcherAtTheDoorFindsHimButAStrollerHardly()
        {
            Assert.That(SecondsToFind(NpcMood.Search), Is.InRange(1f, 4f));
            Assert.That(SecondsToFind(NpcMood.Calm), Is.GreaterThan(4f));
        }

        [Test]
        public void KnowledgeRunsOutWhenNobodyCanCome()
        {
            TestWorld world = RunWorlds.Room();
            Npc foe = Foe(world, new Vec2(260f, 0f), looksAtHim: true);
            Enter(world);
            foe.Removed = true;
            world.Step((int)(Tuning.KnownSeconds * Sim.TickRate) + 5);
            Assert.That(world.Big.IsHidden, Is.True);
            Assert.That(world.Big.Hideout.KnownLeft, Is.Zero);
            Assert.That(world.Big.Hideout.Witnesses, Is.Empty);
            Assert.That(Has(world, "notices.hideout_forgotten"), Is.True);
        }

        [Test]
        public void OnlyOneOpensAtATimeAndAFightCallsHimAway()
        {
            TestWorld world = RunWorlds.Room();
            Npc near = Foe(world, new Vec2(150f, 0f), looksAtHim: true);
            Npc far = Foe(world, new Vec2(200f, 60f), looksAtHim: true);
            Enter(world);
            Assert.That(world.Big.Hideout.Witnesses.Count, Is.EqualTo(2));
            world.StepUntil(() => world.Big.Hideout.OpenSeconds > 0.3f, 6f);
            Npc opener = world.Floor.FindNpc(world.Big.Hideout.OpenerId);
            CombatMoves.EnterCombat(world.Context, opener, world.Small);
            world.Step();
            Assert.That(world.Big.Hideout.OpenerId, Is.EqualTo(opener == near ? far.Id : near.Id));
            Assert.That(world.Big.Hideout.OpenSeconds, Is.LessThan(0.1f), "Der Nächste fängt von vorn an.");
        }

        [Test]
        public void AttacksAgainstHimAreCalledOff()
        {
            TestWorld world = RunWorlds.Room();
            Npc foe = Foe(world, new Vec2(200f, 0f), looksAtHim: true);
            world.MakeFight(foe, world.Big);
            Prop locker = HideoutTests.Beside(world, "locker");
            HideoutService.Enter(world.Context, world.Big, locker);
            Assert.That(foe.Brain.Mood, Is.EqualTo(NpcMood.Search));
            Assert.That(world.Floor.Director.Rights.Any(right => right.TargetId == world.Big.Id), Is.False);
            world.Step(20);
            Assert.That(world.Floor.Director.Rights.Any(right => right.TargetId == world.Big.Id), Is.False);
        }

        [Test]
        public void ResidentsReportOnlyDuringAHunt()
        {
            Assert.That(ReportedByResident(stars: 0), Is.False);
            Assert.That(ReportedByResident(stars: 1), Is.True);
        }

        [Test]
        public void ACameraThatSeesHimCallsTheGuards()
        {
            var world = new TestWorld(new TestMap("############", "#..........#", "#..A.......#", "#..........#", "############")
            {
                RestrictedTiles = "1, 1, 10, 3"
            });
            RunWorlds.AddProp(world, "camera", world.Big.Pos + new Vec2(150f, 0f));
            Prop locker = HideoutTests.Beside(world, "locker");
            HideoutService.Enter(world.Context, world.Big, locker);
            Assert.That(world.Big.Hideout.IsReported, Is.True);
            Assert.That(world.Floor.Alarm.IsActive, Is.True);
        }

        [Test]
        public void ABossIsNotFooled()
        {
            TestWorld world = RunWorlds.Room(5);
            Prop locker = HideoutTests.Beside(world, "locker");
            HideoutService.Enter(world.Context, world.Big, locker);
            Npc boss = RunWorlds.AddNpc(world, TestContent.Db.Bosses.All[0].Id, world.Spot('2'), SpawnRole.Boss);
            Assert.That(world.Hit(world.Big, 5f, SourceSide.Npc, sourceId: boss.Id).IsApplied, Is.True);
        }

        private static float SecondsToFind(NpcMood mood)
        {
            TestWorld world = RunWorlds.Room();
            Prop locker = HideoutTests.Beside(world, "locker");
            HideoutService.Enter(world.Context, world.Big, locker);
            Npc foe = Foe(world, new Vec2(45f, -5f), looksAtHim: true);
            for (int i = 0; i < 10 * Sim.TickRate; i++)
            {
                foe.Brain.Mood = mood;
                foe.Brain.LookLeft = 1f;
                foe.Brain.MoodLeft = 9f;
                foe.Facing = -Vec2.Right;
                HideoutHunt.Step(world.Context, world.Big, locker);
                if (world.Big.Hideout.KnownLeft > 0f)
                {
                    return i / (float)Sim.TickRate;
                }
            }

            return float.MaxValue;
        }

        private static bool ReportedByResident(int stars)
        {
            TestWorld world = RunWorlds.Room();
            world.Context.Run.Wanted.Stars = stars;
            Npc resident = RunWorlds.AddNpc(world, "civilian", world.Big.Pos + new Vec2(120f, 0f));
            resident.Facing = -Vec2.Right;
            Prop locker = RunWorlds.AddProp(world, "locker", world.Big.Pos + new Vec2(0f, -34f));
            HideoutService.Enter(world.Context, world.Big, locker);
            return world.Big.Hideout.IsReported;
        }

        private static Npc Foe(TestWorld world, Vec2 offset, bool looksAtHim)
        {
            Npc foe = RunWorlds.AddNpc(world, TestContent.Brawler, world.Big.Pos + offset);
            foe.Facing = looksAtHim ? -offset.Normalized : offset.Normalized;
            foe.Brain.Mood = NpcMood.Calm;
            return foe;
        }

        // Ohne Haltezeit: Der Gegner entdeckte ihn sonst schon vorher.
        private static void Enter(TestWorld world)
        {
            Prop locker = RunWorlds.AddProp(world, "locker", world.Big.Pos + new Vec2(0f, -34f));
            world.Small.Ability.CloakLeft = 1000f;
            HideoutService.Enter(world.Context, world.Big, locker);
            world.Step();
        }

        private static bool Has(TestWorld world, string notice)
        {
            return world.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == notice);
        }
    }
}
