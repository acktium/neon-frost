using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Vergleicht Niedergang, Klon-Chips, Aufzug und den Neubeginn je Ebene mit docs/vorlage/bereich_kernspiel.md.</summary>
    public sealed class RRuleRunTests
    {
        [Test]
        public void HelpingUpTakesTwoPointTwoSecondsAndGivesFortyPercent()
        {
            TestWorld world = RunWorlds.Room();
            MotionService.Teleport(world.Small, world.Spot('1'));
            world.Hit(world.Small, 100000f);
            Assert.That(world.StepUntil(() => !world.Small.IsDowned, 2.1f, RunWorlds.HoldUse), Is.False);
            Assert.That(world.StepUntil(() => !world.Small.IsDowned, 0.2f, RunWorlds.HoldUse), Is.True);
            Assert.That(world.Small.HealthFraction, Is.EqualTo(0.4f).Within(0.01f));
            Assert.That(world.Small.InvulnerableLeft, Is.EqualTo(2.5f).Within(0.05f));
        }

        [Test]
        public void AChipBringsBothBackAfterOnePointSixSeconds()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.KnockDownAll(world);
            world.Step((int)(1.5f * Sim.TickRate));
            Assert.That(world.Big.IsDowned && world.Small.IsDowned, Is.True);
            world.Step((int)(0.2f * Sim.TickRate));
            foreach (Player player in world.Floor.Players)
            {
                Assert.That(player.IsDowned, Is.False);
                Assert.That(player.HealthFraction, Is.EqualTo(0.7f).Within(0.01f));
                Assert.That(player.InvulnerableLeft, Is.EqualTo(3.5f).Within(0.15f));
            }

            Assert.That(world.Context.Run.Chips, Is.EqualTo(1), "Einer rettet beide.");
        }

        [Test]
        public void OneBrotherOnTheGroundNeverCostsAChip()
        {
            TestWorld world = RunWorlds.Room();
            world.Hit(world.Small, 100000f);
            world.Step(10 * Sim.TickRate);
            Assert.That(world.Small.IsDowned, Is.True);
            Assert.That(world.Context.Run.Chips, Is.EqualTo(2));
            Assert.That(world.Floor.Outcome, Is.EqualTo(FloorOutcome.Running));
        }

        [Test]
        public void ElevatorWaitsForBothAndNeverLeavesABrotherBehind()
        {
            TestWorld world = RunWorlds.Room();
            world.Floor.Elevator.IsOpen = true;
            MotionService.Teleport(world.Big, world.Floor.Elevator.Pos);
            world.Step(3 * Sim.TickRate);
            Assert.That(world.Floor.Outcome, Is.EqualTo(FloorOutcome.Running), "Milo fehlt noch.");

            world.Hit(world.Small, 100000f);
            world.Step(3 * Sim.TickRate);
            Assert.That(world.Floor.Outcome, Is.EqualTo(FloorOutcome.Running), "Milo liegt am Boden.");
            Assert.That(world.CountEvents(SimEventKind.Notice), Is.GreaterThan(0));

            HelpUp(world);
            MotionService.Teleport(world.Small, world.Floor.Elevator.Pos + new Vec2(-60f, 0f));
            world.Step((int)(1.1f * Sim.TickRate));
            Assert.That(world.Floor.Outcome, Is.EqualTo(FloorOutcome.Running));
            world.Step((int)(0.2f * Sim.TickRate));
            Assert.That(world.Floor.Outcome, Is.EqualTo(FloorOutcome.Completed));
        }

        /// <summary>Kai hilft Milo auf, wo er liegt.</summary>
        private static void HelpUp(TestWorld world)
        {
            MotionService.Teleport(world.Big, world.Small.Pos + new Vec2(30f, 0f));
            Assert.That(world.StepUntil(() => !world.Small.IsDowned, 3f, RunWorlds.HoldUse), Is.True);
            MotionService.Teleport(world.Big, world.Floor.Elevator.Pos);
        }

        [Test]
        public void SetbackHalvesCreditsAndRebuildsTheFloorBeforeWithoutLeftovers()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(7, "tank", "runner", startFloor: 4));
            FloorState lost = session.Floor;
            session.Run.Chips = 0;
            session.Run.Credits = 301;
            foreach (Player player in lost.Players)
            {
                player.Motion.RollCooldown = 5f;
                player.Ability.CooldownLeft = 9f;
                player.InvulnerableLeft = 0f;
                DamageService.Apply(session.Context, player, new HitRequest { Damage = 100000f, Side = SourceSide.World });
            }

            for (int i = 0; i < 10 * Sim.TickRate && session.Run.Floor == 4; i++)
            {
                session.Step(default);
            }

            Assert.That(session.Run.Floor, Is.EqualTo(3));
            Assert.That(session.Run.Credits, Is.EqualTo(150));
            FloorState floor = session.Floor;
            Assert.That(floor, Is.Not.SameAs(lost));
            Assert.That(floor.Time, Is.Zero);
            Assert.That(floor.Projectiles.Count + floor.Zones.Count + floor.NoiseList.Count + floor.Director.Rights.Count, Is.Zero);
            foreach (Player player in floor.Players)
            {
                Assert.That(player.HealthFraction, Is.EqualTo(0.6f).Within(0.02f));
                Assert.That(player.Motion.RollCooldown + player.Ability.CooldownLeft, Is.Zero);
                Assert.That(player.InvulnerableLeft, Is.EqualTo(3f).Within(0.05f));
                Assert.That(player.Mode, Is.EqualTo(PlayerMode.Free));
            }
        }
    }
}
