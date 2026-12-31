using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Verstecke ohne Gegner: Einsteigen, Aussteigen, wer nicht hineinkommt und was einen wieder hinauswirft.</summary>
    public sealed class HideoutTests
    {
        private static readonly HideoutTuning Tuning = TestContent.Db.Tuning.Hideout;

        [Test]
        public void HoldingClimbsInAndOnlyANewPressClimbsOut()
        {
            TestWorld world = RunWorlds.Room();
            Prop locker = Beside(world, "locker");
            Vec2 entry = world.Big.Pos;
            world.Step(30, RunWorlds.HoldUse);
            Assert.That(world.Big.IsHidden, Is.False, "Die Haltezeit ist noch nicht um.");
            world.Step(200, RunWorlds.HoldUse);
            Assert.That(world.Big.IsHidden, Is.True, "Weiter halten steigt nicht wieder aus.");
            Assert.That(world.Big.Pos, Is.EqualTo(locker.Pos));
            Assert.That(world.Big.Hideout.PropId, Is.EqualTo(locker.Id));
            Assert.That(Has(world, "notices.hideout_safe"), Is.True);
            world.Step(1);
            world.Step(60, RunWorlds.HoldUse);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
            Assert.That(Vec2.Distance(world.Big.Pos, entry), Is.LessThan(1f));
            Assert.That(world.Big.Hideout.PropId, Is.Zero);
            world.Step(120, RunWorlds.HoldUse);
            Assert.That(world.Big.IsHidden, Is.False, "Und steigt auch nicht gleich wieder ein.");
        }

        [Test]
        public void TapModeNeedsASecondTapToClimbOut()
        {
            var options = new RunOptions(tapsToInteract: true);
            var world = new TestWorld(new TestMap("############", "#..........#", "#..A.......#", "#..........#", "############"),
                options: options);
            Beside(world, "locker");
            RunWorlds.Use(world);
            world.Step(150);
            Assert.That(world.Big.IsHidden, Is.True);
            RunWorlds.Use(world);
            world.Step(60);
            Assert.That(world.Big.IsHidden, Is.False);
        }

        [Test]
        public void InsideNothingWorksAndNothingIsRemembered()
        {
            TestWorld world = Hidden(out Prop locker);
            Vec2 aim = world.Big.Pos + Vec2.Right * 100f;
            world.Step(20, Inputs.AimAt(aim, pressed: Buttons.Fire | Buttons.Melee | Buttons.Dodge | Buttons.Ability, move: Vec2.Right));
            Assert.That(world.CountEvents(SimEventKind.Shot) + world.CountEvents(SimEventKind.Swing), Is.Zero);
            Assert.That(world.Big.Pos, Is.EqualTo(locker.Pos));
            Climb(world);
            world.Step(30);
            Assert.That(world.CountEvents(SimEventKind.Shot) + world.CountEvents(SimEventKind.Roll), Is.Zero);
        }

        [Test]
        public void OnlyOneBrotherFitsAndTheOtherIsToldSo()
        {
            TestWorld world = Hidden(out Prop locker);
            MotionService.Teleport(world.Small, world.Big.Hideout.AccessPos);
            Assert.That(InteractionList.TryFind(world.Context, world.Small, out InteractionTarget target), Is.True);
            Assert.That(target.Id, Is.EqualTo(locker.Id));
            Assert.That(target.Refusal, Is.EqualTo("stations.hideout_taken"));
            world.Step(150, small: RunWorlds.HoldUse);
            Assert.That(world.Small.IsHidden, Is.False);
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Refused && e.SourceId == world.Small.Id), Is.True);
        }

        [Test]
        public void ABrokenHideoutThrowsHimOut()
        {
            TestWorld world = Hidden(out Prop locker);
            PropDamageService.Damage(world.Context, locker, HitRequest.Overkill, 0, SourceSide.World);
            world.Step();
            AssertOutside(world);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
        }

        [Test]
        public void GoingDownInsideLeavesHimInFrontWhereHeCanBeHelped()
        {
            TestWorld world = Hidden(out _);
            world.Hit(world.Big, 100000f, flags: HitFlags.Explosion);
            world.Step();
            Assert.That(world.Big.IsDowned, Is.True);
            AssertOutside(world);
            MotionService.Teleport(world.Small, world.Big.Pos + new Vec2(0f, 30f));
            Assert.That(world.StepUntil(() => !world.Big.IsDowned, 10f, small: RunWorlds.HoldUse), Is.True);
        }

        [TestCase(StatusKind.Burning)]
        [TestCase(StatusKind.Stunned)]
        [TestCase(StatusKind.Frozen)]
        public void HurtingStatesDriveHimOut(StatusKind kind)
        {
            TestWorld world = Hidden(out _);
            StatusService.Start(world.Context, world.Big, kind, 1f, 0, SourceSide.World);
            world.Step(2);
            AssertOutside(world);
            Assert.That(world.Big.Status.Has(kind), Is.True, "Das Versteck heilt nichts.");
        }

        [Test]
        public void BulletsAndBlowsMissHimButBlastsDoNot()
        {
            TestWorld world = Hidden(out _);
            Assert.That(world.Hit(world.Big, 5f, SourceSide.Npc).IsApplied, Is.False);
            Assert.That(world.Hit(world.Big, 5f, SourceSide.Brother, sourceId: world.Small.Id).IsApplied, Is.False);
            Assert.That(world.Hit(world.Big, 5f, SourceSide.Npc, HitFlags.Explosion).IsApplied, Is.True);
        }

        [Test]
        public void NoPushMovesHim()
        {
            TestWorld world = Hidden(out Prop locker);
            MotionService.Push(world.Context, world.Big, Vec2.Right, 900f);
            world.Step(10);
            Assert.That(world.Big.Pos, Is.EqualTo(locker.Pos));
        }

        [Test]
        public void ElevatorWaitsUntilHeClimbsOut()
        {
            TestWorld world = RunWorlds.Room();
            ElevatorState elevator = world.Floor.Elevator;
            elevator.IsOpen = true;
            MotionService.Teleport(world.Small, elevator.Pos + new Vec2(0f, -30f));
            MotionService.Teleport(world.Big, elevator.Pos + new Vec2(-40f, -30f));
            Beside(world, "locker", new Vec2(-30f, 0f));
            Climb(world);
            Assert.That(world.Big.IsHidden, Is.True);
            world.Step(300);
            Assert.That(world.Floor.Outcome, Is.Not.EqualTo(FloorOutcome.Completed));
            Assert.That(HudPreview.Elevator(world.Floor).Missing, Is.EqualTo(world.Big), "Die Anzeige nennt ihn.");
            Climb(world);
            Assert.That(world.StepUntil(() => world.Floor.Outcome == FloorOutcome.Completed, 10f), Is.True);
        }

        [Test]
        public void HelpingUpComesFirstAndAHiddenBrotherStillCountsAsStanding()
        {
            TestWorld world = Hidden(out _);
            world.Hit(world.Small, 100000f);
            world.Step(30);
            Assert.That(world.Floor.Defeat.AllDownSeconds, Is.Zero);
            MotionService.Teleport(world.Small, world.Big.Hideout.AccessPos);
            Climb(world);
            Assert.That(InteractionList.TryFind(world.Context, world.Big, out InteractionTarget target), Is.True);
            Assert.That(target.Id, Is.EqualTo(world.Small.Id), "Aufhelfen geht vor Verstecken.");
        }

        [Test]
        public void SneakingPutsTheHideoutBeforeTheDoor()
        {
            var world = new TestWorld(new TestMap("############", "#....#.....#", "#...AL.....#", "#....#.....#", "############"));
            Prop locker = Beside(world, "locker", new Vec2(-34f, 0f));
            Assert.That(InteractionList.TryFind(world.Context, world.Big, out InteractionTarget upright), Is.True);
            Assert.That(upright.Id, Is.Not.EqualTo(locker.Id));
            world.Big.Motion.IsSneaking = true;
            InteractionList.TryFind(world.Context, world.Big, out InteractionTarget sneaking);
            Assert.That(sneaking.Id, Is.EqualTo(locker.Id));
        }

        [Test]
        public void ANewFloorBeginsOutside()
        {
            TestWorld world = Hidden(out _);
            Assert.That(world.Big.IsHidden, Is.True);
            RunState run = world.Context.Run;
            run.Floor = 2;
            FloorContext next = FloorBuilder.Build(TestContent.Db, TestContent.Blocks, run, world.Floor.Level,
                new System.Collections.Generic.List<SimEvent>());
            Player big = next.Floor.PlayerOf(BrotherId.Big);
            Assert.That(big.Mode, Is.EqualTo(PlayerMode.Free));
            Assert.That(big.Hideout.PropId, Is.Zero);
        }

        [Test]
        public void TheBotNeverHidesAndClimbsOutIfHeIsInside()
        {
            TestWorld world = RunWorlds.Room();
            Beside(world, "locker");
            var bot = new BotBrother(BrotherId.Big);
            var goal = new BotGoal(world.Big.Pos + new Vec2(100f, 0f), 987654, false);
            for (int i = 0; i < 240; i++)
            {
                world.Step(1, bot.Think(world.Context, goal));
                Assert.That(world.Big.IsHidden, Is.False);
            }

            TestWorld inside = Hidden(out _);
            for (int i = 0; i < 90 && inside.Big.IsHidden; i++)
            {
                inside.Step(1, bot.Think(inside.Context, goal));
            }

            Assert.That(inside.Big.IsHidden, Is.False);
        }

        [Test]
        public void TheWayOutIsFreeEvenIfTheOldPlaceIsNot()
        {
            TestWorld world = Hidden(out _);
            RunWorlds.AddProp(world, "crate", world.Big.Hideout.EntryPos);
            world.Step();
            Climb(world);
            Assert.That(world.Big.IsHidden, Is.False);
            AssertOutside(world);
        }

        internal static Prop Beside(TestWorld world, string id, Vec2? offset = null)
        {
            Prop prop = RunWorlds.AddProp(world, id, world.Big.Pos + (offset ?? new Vec2(0f, -34f)));
            world.Step();
            return prop;
        }

        /// <summary>Hält die Taste, bis Kai ein- oder ausgestiegen ist, und lässt los.</summary>
        internal static void Climb(TestWorld world)
        {
            bool wasHidden = world.Big.IsHidden;
            world.Step(1);
            world.StepUntil(() => world.Big.IsHidden != wasHidden, 2f, RunWorlds.HoldUse);
            world.Step(1);
        }

        private static TestWorld Hidden(out Prop locker)
        {
            TestWorld world = RunWorlds.Room();
            locker = Beside(world, "locker");
            Climb(world);
            Assert.That(world.Big.IsHidden, Is.True);
            return world;
        }

        private static bool Has(TestWorld world, string notice)
        {
            return world.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == notice);
        }

        private static void AssertOutside(TestWorld world)
        {
            Assert.That(world.Big.Hideout.PropId, Is.Zero);
            Assert.That(world.Big.IsHidden, Is.False);
            float radius = MotionService.CollisionRadius(world.Context.Tuning, world.Big);
            Assert.That(Collision.IsFree(world.Floor, world.Big.Pos, radius), Is.True, "Er steht nicht in einem Ding.");
        }
    }
}
