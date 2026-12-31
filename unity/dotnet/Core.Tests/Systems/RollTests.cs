using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Systems
{
    /// <summary>Prüft die Ausweichrolle: Weite, Dauer, Schutz, Abklingzeit und was währenddessen erlaubt ist.</summary>
    public sealed class RollTests
    {
        private static readonly PlayerTuning Tuning = TestContent.Db.Tuning.Player;

        [Test]
        public void RollCoversTheDistanceGivenByItsSpeedAndDuration()
        {
            var world = new TestWorld("#################", "#A..............#", "#################");
            float expected = (Tuning.RollStartPxPerSecond + Tuning.RollEndPxPerSecond) / 2f * Tuning.RollSeconds;
            Vec2 start = world.Big.Pos;
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            int ticks = 1;
            while (world.Big.Mode == PlayerMode.Rolling)
            {
                world.Step();
                ticks++;
            }

            Assert.That(world.Big.Pos.X - start.X, Is.EqualTo(expected).Within(1f));
            Assert.That(ticks, Is.EqualTo((int)MathF.Ceiling(Tuning.RollSeconds * Sim.TickRate)));
        }

        [Test]
        public void RollProtectsForItsFullTimeAndNotLonger()
        {
            var world = new TestWorld("#################", "#A..............#", "#################");
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            int protectedTicks = (int)(Tuning.RollInvulnerableSeconds * Sim.TickRate) - 1;
            world.Step(protectedTicks);
            Assert.That(world.Hit(world.Big, 10f).IsApplied, Is.False);
            world.Step(3);
            Assert.That(world.Hit(world.Big, 10f).HealthLost, Is.EqualTo(10f));
        }

        [Test]
        public void SecondRollWaitsForTheCooldownButTheButtonIsRemembered()
        {
            var world = new TestWorld("##########################", "#A.......................#", "##########################");
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            world.Step(10, Inputs.Press(Buttons.Dodge, Vec2.Right));
            Assert.That(world.CountEvents(SimEventKind.Roll), Is.EqualTo(1));

            float wait = Tuning.RollCooldownSeconds - 11 * Sim.Dt - Tuning.BufferSeconds / 2f;
            world.Step((int)(wait * Sim.TickRate));
            world.Step(1, Inputs.Press(Buttons.Dodge, Vec2.Right));
            Assert.That(world.CountEvents(SimEventKind.Roll), Is.EqualTo(1));
            world.Step((int)(Tuning.BufferSeconds * Sim.TickRate));
            Assert.That(world.CountEvents(SimEventKind.Roll), Is.EqualTo(2));
        }

        [Test]
        public void RollWithoutMovementGoesWhereTheBrotherLooks()
        {
            var world = new TestWorld("##########", "#...A....#", "#........#", "#........#", "#........#", "#........#");
            Vec2 start = world.Big.Pos;
            world.Step(20, Inputs.AimAt(start + Vec2.Down * 100f, pressed: Buttons.Dodge));
            Assert.That(world.Big.Pos.Y, Is.GreaterThan(start.Y + 50f));
            Assert.That(world.Big.Pos.X, Is.EqualTo(start.X).Within(0.1f));
        }

        [TestCase(PlayerMode.Rolling, PlayerAction.Shoot, true)]
        [TestCase(PlayerMode.Rolling, PlayerAction.Item, true)]
        [TestCase(PlayerMode.Rolling, PlayerAction.Ability, true)]
        [TestCase(PlayerMode.Rolling, PlayerAction.SwitchWeapon, true)]
        [TestCase(PlayerMode.Rolling, PlayerAction.Melee, true)]
        [TestCase(PlayerMode.Rolling, PlayerAction.Roll, false)]
        [TestCase(PlayerMode.Channeling, PlayerAction.Roll, true)]
        [TestCase(PlayerMode.Channeling, PlayerAction.Move, false)]
        public void ModeTableAllowsWhatItShould(PlayerMode mode, PlayerAction action, bool isAllowed)
        {
            Assert.That(PlayerRules.Can(mode, action), Is.EqualTo(isAllowed));
        }

        [TestCase(PlayerMode.Stunned)]
        [TestCase(PlayerMode.Frozen)]
        [TestCase(PlayerMode.Asleep)]
        [TestCase(PlayerMode.Downed)]
        public void HelplessModesAllowNothing(PlayerMode mode)
        {
            foreach (PlayerAction action in (PlayerAction[])Enum.GetValues(typeof(PlayerAction)))
            {
                Assert.That(PlayerRules.Can(mode, action), Is.False, action.ToString());
            }
        }
    }
}
