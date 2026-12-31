using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Systems
{
    /// <summary>Prüft Laufen, Wände, Rückstoß und die Leine im Bildmodus "Nie geteilt".</summary>
    public sealed class MovementTests
    {
        [Test]
        public void WalkingReachesTheClassSpeed()
        {
            var world = new TestWorld("#################", "#A..............#", "#################");
            world.Step(30, Inputs.Walk(Vec2.Right));
            Assert.That(world.Big.Velocity.Length, Is.EqualTo(world.Big.Class.SpeedPxPerSecond).Within(1f));
        }

        [Test]
        public void WallStopsTheBodyAndTheOtherAxisSlidesAlong()
        {
            var world = new TestWorld("##########", "#A.......#", "#........#", "#........#", "#........#", "#........#");
            world.Step(60, Inputs.Walk(new Vec2(-1f, 1f).Normalized));
            float radius = MotionService.CollisionRadius(world.Context.Tuning, world.Big);
            Assert.That(world.Big.Pos.X, Is.GreaterThanOrEqualTo(Sim.TilePx + radius - 0.01f));
            Assert.That(world.Big.Pos.Y, Is.GreaterThan(world.Spot('A').Y + 100f));
        }

        [Test]
        public void TurningBackOnIceBrakesInsteadOfAccelerating()
        {
            var world = new TestWorld("#################", "#~~~~~~~A~~~~~~~#", "#################");
            MotionService.Teleport(world.Big, world.Spot('A') + new Vec2(-60f, 0f));
            world.Big.Velocity = new Vec2(200f, 0f);
            PlayerTuning tuning = world.Context.Tuning.Player;
            float wanted = -world.Big.Class.SpeedPxPerSecond;
            float expected = 200f + (wanted - 200f) * (1f - MathF.Exp(-tuning.IceBrakingPerSecond * Sim.Dt));
            world.Step(1, Inputs.Walk(-Vec2.Right));
            Assert.That(world.Big.Velocity.X, Is.EqualTo(expected).Within(0.1f));
        }

        [Test]
        public void KnockbackPushesAndFadesAndIsCapped()
        {
            var world = new TestWorld("#################", "#u..............#", "#################", "A");
            MotionService.Push(world.Context, world.Npc, Vec2.Right, 100000f);
            Assert.That(world.Npc.Knockback.Length, Is.EqualTo(world.Context.Tuning.Combat.KnockbackMaxPxPerSecond).Within(0.5f));
            world.Step(120);
            Assert.That(world.Npc.Knockback.Length, Is.EqualTo(0f));
            Assert.That(world.Npc.Pos.X, Is.GreaterThan(world.Spot('u').X + 40f));
        }

        [Test]
        public void KeepTogetherStopsTheBrothersAtTheLargestDistance()
        {
            PlayerTuning tuning = TestContent.Db.Tuning.Player;
            int width = (int)(tuning.KeepTogetherWidthPx / Sim.TilePx) + 8;
            string floor = "#AB" + new string('.', width) + "#";
            string wall = new string('#', floor.Length);
            var world = new TestWorld(new TestMap(wall, floor, wall), options: new RunOptions(keepTogether: true));
            world.Step(900, default, Inputs.Walk(Vec2.Right));
            Assert.That(world.Small.Pos.X - world.Big.Pos.X, Is.LessThanOrEqualTo(tuning.KeepTogetherWidthPx));
            Assert.That(world.Small.Pos.X - world.Big.Pos.X, Is.GreaterThan(tuning.KeepTogetherWidthPx * 0.9f));

            float before = world.Small.Pos.X;
            world.Step(30, default, Inputs.Walk(-Vec2.Right));
            Assert.That(world.Small.Pos.X, Is.LessThan(before - 50f), "Zurück geht es ungebremst.");
        }

        [Test]
        public void StepsAreHeardAndSneakingIsQuieter()
        {
            var world = new TestWorld("#################", "#A..............#", "#################");
            world.Step(60, Inputs.Walk(Vec2.Right));
            float loud = LastStepRadius(world);
            world.Step(60, new PlayerCommand(-Vec2.Right, Vec2.Zero, false, Buttons.Sneak, Buttons.None));
            Assert.That(LastStepRadius(world), Is.LessThan(loud));
        }

        private static float LastStepRadius(TestWorld world)
        {
            for (int i = world.Events.Count - 1; i >= 0; i--)
            {
                if (world.Events[i].Kind == SimEventKind.Footstep)
                {
                    return world.Events[i].Amount;
                }
            }

            throw new InvalidOperationException("Kein Schritt zu hören.");
        }
    }
}
