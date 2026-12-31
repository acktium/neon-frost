using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

// Nicht "Tests.Player": Der Name verdeckte in allen Tests die Klasse Player.
namespace NeonFrost.Core.Tests.PlayerActions
{
    /// <summary>Prüft Modus-Tabelle, Puffer, Sprunghieb, Zielhilfe, Niederschlag und Ablenkung.</summary>
    public sealed class PlayerActionTests
    {
        private static readonly PlayerTuning Tuning = TestContent.Db.Tuning.Player;
        private static readonly string[] Hall = { "################", "#.A............#", "#..............#", "################" };

        [TestCase(PlayerMode.Free, "Move Shoot Melee Roll Ability Item Interact SwitchWeapon")]
        [TestCase(PlayerMode.Rolling, "Shoot Melee Ability Item SwitchWeapon")]
        [TestCase(PlayerMode.Leaping, "Move Shoot Melee Roll Ability Item Interact SwitchWeapon")]
        [TestCase(PlayerMode.Dashing, "")]
        [TestCase(PlayerMode.Ramming, "")]
        [TestCase(PlayerMode.Channeling, "Roll")]
        [TestCase(PlayerMode.Stunned, "")]
        [TestCase(PlayerMode.Frozen, "")]
        [TestCase(PlayerMode.Asleep, "")]
        [TestCase(PlayerMode.Downed, "")]
        [TestCase(PlayerMode.Hidden, "Interact")]
        public void ModeAllowsExactlyTheseActions(PlayerMode mode, string expected)
        {
            IEnumerable<PlayerAction> actions = ((PlayerAction[])Enum.GetValues(typeof(PlayerAction)))
                .Where(action => PlayerRules.Can(mode, action));
            Assert.That(string.Join(" ", actions), Is.EqualTo(expected));
        }

        [TestCase(PlayerMode.Dashing)]
        [TestCase(PlayerMode.Stunned)]
        [TestCase(PlayerMode.Downed)]
        public void ForbiddenModeReallyStopsWalkingShootingAndMelee(PlayerMode mode)
        {
            var world = new TestWorld(Hall);
            PlayerModes.Enter(world.Big, mode, 10f);
            Vec2 start = world.Big.Pos;
            world.Step(5, Inputs.AimAt(start + Vec2.Right * 100f, pressed: Buttons.Fire | Buttons.Melee | Buttons.Dodge, move: Vec2.Right));
            Assert.That(world.CountEvents(SimEventKind.Shot) + world.CountEvents(SimEventKind.Swing)
                + world.CountEvents(SimEventKind.Roll), Is.EqualTo(0));
            Assert.That(world.Big.Pos, Is.EqualTo(start));
        }

        [Test]
        public void ShotPressedTooEarlyFallsWhenThePauseEnds()
        {
            var world = new TestWorld(Hall);
            PlayerCommand press = Inputs.AimAt(world.Spot('A') + Vec2.Right * 100f, pressed: Buttons.Fire);
            PlayerCommand tap = new PlayerCommand(Vec2.Zero, press.Aim, true, Buttons.None, Buttons.Fire);
            world.Step(1, tap);
            world.Step(1, tap);
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.EqualTo(1));
            world.Step(20);
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.EqualTo(2));
        }

        [Test]
        public void NothingIsRememberedOnTheGround()
        {
            var world = new TestWorld(Hall);
            PlayerModes.Enter(world.Big, PlayerMode.Downed, 0f);
            world.Step(1, Inputs.Press(Buttons.Fire | Buttons.Dodge | Buttons.Melee));
            Assert.That(world.Big.Input.FireBuffer + world.Big.Input.RollBuffer + world.Big.Input.MeleeBuffer, Is.EqualTo(0f));
        }

        [Test]
        public void EmptyGunHandsOverToTheOtherButWaitsForANewPress()
        {
            var world = new TestWorld(Hall);
            WeaponSlot empty = world.Big.Weapons.GunList[1];
            empty.Magazine = 0;
            empty.Reserve = 0;
            world.Big.Weapons.ActiveGun = 1;
            PlayerCommand fire = Inputs.AimAt(world.Spot('A') + Vec2.Right * 100f, pressed: Buttons.Fire);
            world.Step(30, fire);
            Assert.That(world.CountEvents(SimEventKind.EmptyClick), Is.EqualTo(1));
            Assert.That(world.Big.Weapons.ActiveGun, Is.EqualTo(0));
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.EqualTo(0));
            world.Step(1, fire);
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.EqualTo(1));
        }

        [Test]
        public void ReloadByHandStartsAtOnce()
        {
            var world = new TestWorld(Hall);
            world.Big.Weapons.Active.Magazine = 2;
            world.Step(1, Inputs.Press(Buttons.Reload));
            Assert.That(world.Big.Weapons.Active.IsReloading, Is.True);
        }

        [Test]
        public void BlowOutOfTheRollLeapsFartherAndHarder()
        {
            var world = new TestWorld("################", "#.A............#", "#.....n........#", "################");
            Npc target = world.Npc;
            target.Health = 10000f;
            world.MakeFight(target, world.Big);
            target.Brain.ReactionLeft = 100f;
            world.Step(1, Inputs.AimAt(world.Spot('A') + Vec2.Right * 300f, pressed: Buttons.Dodge, move: Vec2.Right));
            world.Step(5, Inputs.AimAt(world.Spot('A') + Vec2.Right * 300f));
            MotionService.Teleport(target, world.Big.Pos + Vec2.Right * 80f);
            float before = world.Big.Pos.X;
            world.Step(1, Inputs.AimAt(target.Pos, pressed: Buttons.Melee));
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Leaping));
            SimEvent hit = world.Events.First(e => e.Kind == SimEventKind.Hit);
            Assert.That((hit.Flags & HitFlags.Leap) != 0, Is.True);
            Assert.That(hit.Amount, Is.EqualTo(20f * Tuning.LeapDamageFactor).Within(0.1f), "Testkeule: 20 Schaden.");
            Assert.That(world.Hit(world.Big, 10f).IsApplied, Is.False, "Der Satz schützt kurz.");
            world.StepUntil(() => world.Big.Mode == PlayerMode.Free, 1f);
            Assert.That(world.Big.Pos.X, Is.GreaterThan(before + 5f));
        }

        [Test]
        public void AttackEndsTheCloakAndSurprisesOnce()
        {
            var world = new TestWorld("################", "#A.....n.......#", "################");
            world.Npc.Health = 10000f;
            world.Npc.Brain.Mood = NpcMood.Combat;
            world.Big.Ability.CloakLeft = 5f;
            world.Big.Ability.AmbushFactor = 3f;
            world.Step(1, Inputs.AimAt(world.Npc.Pos, pressed: Buttons.Fire));
            Assert.That(world.Big.Ability.IsCloaked, Is.False);
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Hit) > 0, 2f), Is.True);
            Assert.That(world.Events.First(e => e.Kind == SimEventKind.Hit).Amount, Is.EqualTo(30f).Within(0.1f));
        }

        [Test]
        public void MouseGetsNoAimAssist()
        {
            var world = new TestWorld("##########", "#A.......#", "#....n...#", "#........#", "##########");
            Vec2 point = world.Spot('A') + Vec2.Right * 200f;
            world.Step(1, Inputs.AimAt(point));
            Assert.That(world.Big.Input.AimTargetId, Is.EqualTo(0));
            Assert.That(world.Big.Facing, Is.EqualTo(Vec2.Right));
        }

        [Test]
        public void WineSwaysAroundTheAimWithoutTurningAway()
        {
            var world = new TestWorld(Hall);
            world.Big.Inventory.WineLeft = 100f;
            world.Big.Inventory.WineSwayRadians = 0.1f;
            world.Big.Facing = Vec2.Right;
            float widest = 0f;
            for (int i = 0; i < 600; i++)
            {
                world.Step();
                widest = MathF.Max(widest, MathF.Abs(world.Big.Facing.Angle));
            }

            Assert.That(widest, Is.EqualTo(0.1f).Within(0.01f));
        }

        [Test]
        public void TurningAroundIsAsQuickAsBraking()
        {
            var world = new TestWorld(Hall);
            world.Step(60, Inputs.Walk(Vec2.Right));
            float speed = world.Big.Velocity.X;
            world.Step(3, Inputs.Walk(-Vec2.Right));
            float rest = MathF.Exp(-Tuning.BrakingPerSecond * 3f * Sim.Dt);
            Assert.That(world.Big.Velocity.X, Is.EqualTo(speed * (2f * rest - 1f)).Within(speed * 0.35f));
            Assert.That(world.Big.Velocity.X, Is.LessThan(speed * 0.3f));
        }

        private static TestWorld Behind()
        {
            var world = new TestWorld("##########", "#.Au.....#", "#........#", "##########");
            world.Npc.Facing = Vec2.Right;
            return world;
        }

        private static PlayerCommand Grab(TestWorld world)
        {
            return Inputs.AimAt(world.Npc.Pos, Buttons.Sneak, Buttons.Melee);
        }

        [Test]
        public void GripFromBehindPutsToSleepWithoutDamage()
        {
            TestWorld world = Behind();
            world.Step(1, Inputs.AimAt(world.Npc.Pos, Buttons.Sneak));
            world.Step(1, Grab(world));
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Channeling));
            Assert.That(world.CountEvents(SimEventKind.Swing), Is.EqualTo(0));
            world.Step((int)(world.Context.Tuning.Stealth.TakedownSeconds * Sim.TickRate) + 2, Inputs.AimAt(world.Npc.Pos, Buttons.Sneak));
            Assert.That(world.Npc.Status.Has(StatusKind.Asleep), Is.True);
            Assert.That(world.Npc.Health, Is.EqualTo(world.Npc.MaxHealth));
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
        }

        [Test]
        public void GripBreaksWhenHurtAndFromTheFrontItIsAPlainBlow()
        {
            TestWorld world = Behind();
            world.Step(1, Inputs.AimAt(world.Npc.Pos, Buttons.Sneak));
            world.Step(1, Grab(world));
            world.Step(10);
            world.Hit(world.Big, 5f);
            world.Step(60);
            Assert.That(world.Npc.Status.Has(StatusKind.Asleep), Is.False);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));

            TestWorld front = Behind();
            front.Npc.Facing = -Vec2.Right;
            front.Step(1, Inputs.AimAt(front.Npc.Pos, Buttons.Sneak));
            front.Npc.Facing = -Vec2.Right;
            front.Step(1, Grab(front));
            Assert.That(front.CountEvents(SimEventKind.Swing), Is.EqualTo(1));
        }

        [Test]
        public void BottleHurtsNobodyAndOnlyItsImpactIsHeard()
        {
            var world = new TestWorld("################", "#A...u...X.....#", "################");
            PlayerCommand distract = Inputs.AimAt(world.Spot('u'), pressed: Buttons.Distract);
            world.Step(1, distract);
            Assert.That(world.Big.Motion.DistractCooldown, Is.GreaterThan(0f));
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Impact) > 0, 2f), Is.True);
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(0));
            SimEvent impact = world.Events.First(e => e.Kind == SimEventKind.Impact);
            Assert.That(world.Floor.NoiseList.Any(noise => Vec2.Distance(noise.Pos, impact.Pos) < 1f), Is.True);
            world.Step(1, distract);
            Assert.That(world.CountEvents(SimEventKind.Refused), Is.EqualTo(1));
        }
    }
}
