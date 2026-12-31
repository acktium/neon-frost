using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft das Halten der Aktionstaste: Es nagelt niemanden fest, und wer weggeht, fängt von vorn an.</summary>
    public sealed class HoldingTests
    {
        private static TestWorld Fallen()
        {
            TestWorld world = RunWorlds.Room();
            MotionService.Teleport(world.Small, world.Spot('1'));
            world.Hit(world.Small, 100000f);
            Assert.That(world.Small.IsDowned, Is.True);
            return world;
        }

        [Test]
        public void HelperWalksAndShootsWhileHeHelps()
        {
            TestWorld world = Fallen();
            Vec2 start = world.Big.Pos;
            var left = new PlayerCommand(-Vec2.Right * 0.2f, start + Vec2.Right * 300f, true,
                Buttons.Interact | Buttons.Fire, Buttons.Fire);
            world.Step(20, left);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
            Assert.That(world.Big.Pos.X, Is.LessThan(start.X - 1f), "Er geht.");
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.GreaterThan(0), "Er schießt.");
            Assert.That(world.Big.Interaction.HeldSeconds, Is.GreaterThan(0.2f));
            Assert.That(world.StepUntil(() => !world.Small.IsDowned, 5f, RunWorlds.HoldUse), Is.True);
        }

        [Test]
        public void WalkingAwayOrLettingGoStartsOver()
        {
            TestWorld world = Fallen();
            world.Step(30, RunWorlds.HoldUse);
            Assert.That(world.Big.Interaction.HeldSeconds, Is.GreaterThan(0.4f));
            world.Step(1);
            Assert.That(world.Big.Interaction.HeldSeconds, Is.Zero);

            world.Step(30, RunWorlds.HoldUse);
            MotionService.Teleport(world.Big, world.Spot('2'));
            world.Step(1, RunWorlds.HoldUse);
            Assert.That(world.Big.Interaction.HeldSeconds, Is.Zero);
            Assert.That(world.Small.IsDowned, Is.True);
        }
    }
}
