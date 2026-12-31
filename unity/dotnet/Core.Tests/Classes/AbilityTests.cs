using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Prüft Rammbock, Nanowolke, Tarnfeld, Böllerwurf und Bescherung im laufenden Schritt.</summary>
    public sealed class AbilityTests
    {
        private static readonly string[] Hall =
        {
            "##############", "#............#", "#............#", "#A...........#", "#............#", "#............#", "##############"
        };

        [Test]
        public void ChargeBreaksThroughAWallAndEnds()
        {
            TestWorld world = GearWorld.Of("tank", "############", "#A..#......#", "############");
            float start = world.Big.Pos.X;
            world.Step(1, GearWorld.Ability(world.Big.Pos + Vec2.Right * 300f));
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Ramming));
            world.Step(40);
            float distance = GearWorld.AbilityValue("tank", "seconds") * GearWorld.AbilityValue("tank", "speedPxPerSecond");
            Assert.That(world.Big.Pos.X - start, Is.GreaterThan(distance * 0.95f));
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
        }

        [Test]
        public void ChargeHitsEveryoneOnlyOnce()
        {
            TestWorld world = GearWorld.Of("tank", "############", "#A.u.......#", "############");
            world.Step(40, GearWorld.Ability(world.Big.Pos + Vec2.Right * 300f));
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Hit && e.TargetId == world.Npc.Id), Is.EqualTo(1));
        }

        [Test]
        public void ChargeStopsAtSteel()
        {
            TestWorld world = GearWorld.Of("tank", "XXXXXXXXXXXX", "XA..X......X", "XXXXXXXXXXXX");
            world.Step(40, GearWorld.Ability(world.Big.Pos + Vec2.Right * 300f));
            Assert.That(world.Big.Pos.X, Is.LessThan(4 * 48f));
        }

        [Test]
        public void HealCloudHealsRevivesAndPutsOutFire()
        {
            TestWorld world = GearWorld.Of("medic", "##########", "#A.B.....#", "##########");
            world.Hit(world.Big, 50f);
            StatusService.Start(world.Context, world.Big, StatusKind.Burning, 5f, 0, SourceSide.World);
            ReviveServiceDown(world, world.Small);
            float before = world.Big.Health;
            world.Step(1, GearWorld.Ability(world.Small.Pos));
            Assert.That(world.Big.Health, Is.GreaterThan(before + 10f));
            Assert.That(world.Big.Status.Has(StatusKind.Burning), Is.False);
            Assert.That(world.Small.IsDowned, Is.False);
            float share = GearWorld.AbilityValue("medic", "reviveHealthFraction");
            Assert.That(world.Small.HealthFraction, Is.EqualTo(share).Within(0.02f));
        }

        [Test]
        public void HealCloudWithoutPatientsCostsNothing()
        {
            TestWorld world = GearWorld.Of("medic", "##########", "#A.B.....#", "##########");
            world.Step(1, GearWorld.Ability(world.Small.Pos));
            Assert.That(world.CountEvents(SimEventKind.Refused), Is.EqualTo(1));
            Assert.That(world.Big.Ability.CooldownLeft, Is.EqualTo(0f));
        }

        [Test]
        public void CloakMakesEnemiesLoseTheirTarget()
        {
            TestWorld world = GearWorld.Of("ghost", "##########", "#A.....n.#", "##########");
            world.MakeFight(world.Npc, world.Big);
            float speed = PlayerStats.SpeedOf(world.Context, world.Big);
            world.Step(1, GearWorld.Ability(world.Npc.Pos));
            Assert.That(world.Big.Ability.IsCloaked, Is.True);
            Assert.That(world.Npc.Brain.TargetId, Is.Not.EqualTo(world.Big.Id));
            Assert.That(PlayerStats.SpeedOf(world.Context, world.Big),
                Is.EqualTo(speed * GearWorld.AbilityValue("ghost", "speedFactor")).Within(1f));
        }

        [Test]
        public void FirstShotFromTheCloakHitsHardAndEndsIt()
        {
            TestWorld world = GearWorld.Of("ghost", "##########", "#A...u...#", "##########");
            Vec2 aim = world.Npc.Pos;
            world.Step(1, GearWorld.Ability(aim));
            world.Step(1, Inputs.AimAt(aim, pressed: Buttons.Fire));
            Assert.That(world.Big.Ability.IsCloaked, Is.False);
            Assert.That(PlayerStats.SpeedOf(world.Context, world.Big), Is.EqualTo(world.Big.Class.SpeedPxPerSecond).Within(0.1f));
            Projectile bullet = world.Floor.ProjectileList.Concat(world.Floor.NewProjectiles).First();
            Assert.That(bullet.State.AmbushFactor, Is.EqualTo(GearWorld.AbilityValue("ghost", "ambushDamageFactor")).Within(0.01f));
        }

        [Test]
        public void CloakRunsOutByItself()
        {
            TestWorld world = GearWorld.Of("ghost", Hall);
            world.Step(1, GearWorld.Ability(world.Big.Pos + Vec2.Right * 100f));
            world.Step((int)(GearWorld.AbilityValue("ghost", "seconds") * Sim.TickRate) + 2);
            Assert.That(world.Big.Ability.IsCloaked, Is.False);
            Assert.That(world.Big.Ability.AmbushFactor, Is.EqualTo(1f));
            Assert.That(world.CountEvents(SimEventKind.CloakChanged), Is.EqualTo(2));
        }

        [Test]
        public void ThrownChargeExplodesOnTheFirstEnemyItTouches()
        {
            TestWorld world = GearWorld.Of("pyro", "############", "#A....u....#", "############");
            world.Step(60, GearWorld.Ability(world.Npc.Pos));
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
            Assert.That(world.Npc.Health, Is.LessThan(world.Npc.MaxHealth));
            Assert.That(world.Big.Ability.Thrown.Count, Is.EqualTo(0));
        }

        [Test]
        public void GiftsFlyForwardAndPacksLandBehind()
        {
            TestWorld world = GearWorld.Of("santa", Hall);
            world.Big.Pos = world.Big.Pos + Vec2.Right * 240f;
            world.Step(1, GearWorld.Ability(world.Big.Pos + Vec2.Right * 200f));
            Assert.That(world.Big.Ability.Thrown.Count, Is.EqualTo((int)GearWorld.AbilityValue("santa", "giftCount")));
            Assert.That(world.CountEvents(SimEventKind.LootDropped), Is.EqualTo((int)GearWorld.AbilityValue("santa", "packCount")));
            Assert.That(world.Floor.PickupList.All(pickup => pickup.Pos.X < world.Big.Pos.X), Is.True);
            world.Step(80);
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo((int)GearWorld.AbilityValue("santa", "giftCount")));
        }

        [Test]
        public void JammedAbilityRefusesAndKeepsItsCooldown()
        {
            TestWorld world = GearWorld.Of("runner", Hall);
            world.Big.Ability.JamLeft = 1f;
            world.Step(1, GearWorld.Ability(world.Big.Pos + Vec2.Right * 100f));
            Assert.That(world.CountEvents(SimEventKind.Refused), Is.EqualTo(1));
            Assert.That(world.Big.Ability.CooldownLeft, Is.EqualTo(0f));
        }

        private static void ReviveServiceDown(TestWorld world, Player player)
        {
            world.Hit(player, 10000f);
            if (!player.IsDowned)
            {
                PlayerModes.Enter(player, PlayerMode.Downed, 0f);
            }
        }
    }
}
