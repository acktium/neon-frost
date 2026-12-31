using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Misst die Wirkung der Dauerwirkungen, die nicht als einzelner Wert im Rechenweg stehen.</summary>
    public sealed class PassiveTests
    {
        private static readonly string[] Hall = { "############", "#..........#", "#A..n......#", "#..........#", "############" };

        [Test]
        public void TitanBonesRaiseMaximumAndHealOnce()
        {
            TestWorld world = With("hp", out Player player, hurt: 60f);
            Assert.That(player.MaxHealth, Is.EqualTo(player.Class.Health + GearWorld.ModValue("hp", "amount")));
            Assert.That(world.CountEvents(SimEventKind.Healed), Is.EqualTo(0), "Erst der nächste Schritt sammelt Ereignisse.");
            Assert.That(player.Health, Is.GreaterThan(player.Class.Health - 60f));
        }

        [Test]
        public void MeleeKillsHealWithAPause()
        {
            TestWorld world = With("vamp", out Player player, hurt: 60f);
            float before = player.Health;
            Kill(world, HitFlags.Melee);
            Assert.That(player.Health, Is.EqualTo(before + GearWorld.ModValue("vamp", "health")).Within(0.01f));
            Kill(world, HitFlags.Melee);
            Assert.That(player.Health, Is.EqualTo(before + GearWorld.ModValue("vamp", "health")).Within(0.01f));
            world.Step((int)(GearWorld.ModValue("vamp", "cooldownSeconds") * Sim.TickRate) + 2);
            Kill(world, HitFlags.None);
            Assert.That(player.Health, Is.EqualTo(before + GearWorld.ModValue("vamp", "health")).Within(0.01f));
        }

        [Test]
        public void FreeShotsSpareAmmo()
        {
            TestWorld world = With("ammo", out Player player);
            WeaponSlot gun = player.Weapons.Active;
            gun.Reserve = 100;
            int start = gun.Magazine + gun.Reserve;
            for (int i = 0; i < 4000 && world.CountEvents(SimEventKind.Shot) < 100; i++)
            {
                world.Step(1, Inputs.AimAt(player.Pos + Vec2.Down * 50f, Buttons.Fire));
            }

            int shots = world.CountEvents(SimEventKind.Shot);
            int spent = start - gun.Magazine - gun.Reserve;
            Assert.That(spent, Is.LessThan(shots).And.GreaterThan(shots / 2));
        }

        [Test]
        public void NanoSwarmWaitsThenHealsToItsLimit()
        {
            TestWorld world = With("regen", out Player player);
            HealService.Initialize(player, player.MaxHealth * GearWorld.ModValue("regen", "maxHealthFraction") - 3f, player.MaxHealth);
            world.Floor.NpcList.Clear();
            player.SecondsSinceHurt = 0f;
            float before = player.Health;
            world.Step((int)(GearWorld.ModValue("regen", "delaySeconds") * Sim.TickRate) - 5);
            Assert.That(player.Health, Is.EqualTo(before));
            world.Step(10 * Sim.TickRate);
            Assert.That(player.Health, Is.EqualTo(before + 3f).Within(0.01f));
        }

        [Test]
        public void ShieldRefillsAndKeepsItsLimit()
        {
            TestWorld world = With("shield", out Player player);
            float full = GearWorld.ModValue("shield", "shield");
            Assert.That(player.Shield, Is.EqualTo(full));
            world.Floor.NpcList.Clear();
            world.Hit(player, 4f);
            Assert.That(player.Shield, Is.LessThan(full));
            world.Step((int)((GearWorld.ModValue("shield", "delaySeconds") + 6f) * Sim.TickRate));
            Assert.That(player.Shield, Is.EqualTo(full).Within(0.01f));
        }

        [Test]
        public void SomeKillsExplode()
        {
            TestWorld world = With("boom", out _);
            world.Floor.NpcList.Clear();
            for (int i = 0; i < 60; i++)
            {
                GearWorld.AddNpc(world, TestContent.Brawler, world.Big.Pos + Vec2.Right * 400f);
                world.Hit(world.Floor.NpcList.Last(), 100000f, SourceSide.Brother, sourceId: world.Big.Id);
                world.Step(2);
            }

            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.GreaterThan(2).And.LessThan(30));
        }

        [Test]
        public void FrostSlowsAndSometimesFreezesButNeverBosses()
        {
            TestWorld world = With("frost", out Player player);
            Npc thug = GearWorld.AddNpc(world, "thug", player.Pos + Vec2.Right * 200f);
            Npc boss = GearWorld.AddNpc(world, "krampus", player.Pos + Vec2.Right * 300f);
            world.Hit(thug, 1f, SourceSide.Brother, sourceId: player.Id);
            Assert.That(thug.Status.Has(StatusKind.Slowed), Is.True);
            Assert.That(thug.Status.SlowFactor, Is.EqualTo(GearWorld.ModValue("frost", "speedFactor")).Within(0.001f));
            bool hasFrozen = false;
            for (int i = 0; i < 80; i++)
            {
                world.Hit(boss, 0.1f, SourceSide.Brother, sourceId: player.Id);
                HealService.Initialize(thug, thug.MaxHealth, thug.MaxHealth);
                world.Hit(thug, 0.1f, SourceSide.Brother, sourceId: player.Id);
                hasFrozen |= thug.Status.Has(StatusKind.Frozen);
            }

            Assert.That(hasFrozen, Is.True);
            Assert.That(boss.Status.Has(StatusKind.Frozen), Is.False);
            Assert.That(boss.Status.Has(StatusKind.Slowed), Is.True);
        }

        [Test]
        public void SecondHeartSavesOncePerFloor()
        {
            TestWorld world = With("second", out Player player);
            world.Hit(player, 10000f);
            Assert.That(player.IsStanding, Is.True);
            Assert.That(player.HealthFraction, Is.EqualTo(GearWorld.ModValue("second", "healthFraction")).Within(0.01f));
            player.InvulnerableLeft = 0f;
            world.Hit(player, 10000f);
            Assert.That(player.IsStanding, Is.False);
        }

        [Test]
        public void DroneShootsEnemiesButLeavesCiviliansAlone()
        {
            TestWorld world = With("drone", out _);
            world.Npc.Brain.AttackPauseLeft = 100f;
            world.Step(120);
            Assert.That(world.Npc.Health, Is.LessThan(world.Npc.MaxHealth));

            world = GearWorld.Of("tank", "############", "#A..u......#", "############");
            GearWorld.Install(world, world.Big, "drone");
            world.Step(120);
            Assert.That(world.Npc.Health, Is.EqualTo(world.Npc.MaxHealth));
        }

        [Test]
        public void TeslaSkinShocksMeleeAttackersOnly()
        {
            TestWorld world = With("thorns", out Player player);
            world.Hit(player, 1f, SourceSide.Npc, HitFlags.None, world.Npc.Id);
            Assert.That(world.Npc.Health, Is.EqualTo(world.Npc.MaxHealth));
            world.Hit(player, 1f, SourceSide.Npc, HitFlags.Melee, world.Npc.Id);
            Assert.That(world.Npc.Health, Is.LessThan(world.Npc.MaxHealth));
            Assert.That(world.Npc.Status.Has(StatusKind.Stunned), Is.True);
        }

        [Test]
        public void RollThrowsBulletsBackOnlyWithTheMod()
        {
            foreach (bool hasMod in new[] { false, true })
            {
                TestWorld world = GearWorld.Of("tank", Hall);
                world.Floor.NpcList.Clear();
                if (hasMod)
                {
                    GearWorld.Install(world, world.Big, "dodge");
                }

                Vec2 start = world.Big.Pos;
                Projectile bullet = GearWorld.EnemyBullet(world, start + Vec2.Right * 60f, Vec2.Right * -300f);
                world.Step(12, Inputs.Press(Buttons.Dodge, Vec2.Right));
                Assert.That(bullet.State.IsDeflected, Is.EqualTo(hasMod));
                Assert.That(bullet.Velocity.X > 0f, Is.EqualTo(hasMod));
                Assert.That(world.CountEvents(SimEventKind.Deflected), Is.EqualTo(hasMod ? 1 : 0));
                Assert.That(world.Big.Health, Is.EqualTo(world.Big.MaxHealth));
            }
        }

        [Test]
        public void OwnFireSparesThePyroOnly()
        {
            foreach (string classId in new[] { "pyro", "tank" })
            {
                TestWorld world = GearWorld.Of(classId, "############", "#A.........#", "############");
                ZoneService.StartFire(world.Context, world.Big.Pos, 60f, 3f, world.Big.Id, SourceSide.Brother);
                world.Step(90);
                Assert.That(world.Big.Health < world.Big.MaxHealth, Is.EqualTo(classId != "pyro"), classId);
            }
        }

        [Test]
        public void ForeignFireStillHurtsThePyro()
        {
            TestWorld world = GearWorld.Of("pyro", "############", "#A.........#", "############");
            ZoneService.StartFire(world.Context, world.Big.Pos, 60f, 3f, 0, SourceSide.World);
            world.Step(90);
            Assert.That(world.Big.Health, Is.LessThan(world.Big.MaxHealth));
        }

        [Test]
        public void HackerSeesEnemiesThroughWalls()
        {
            TestWorld world = GearWorld.Of("hacker", Hall);
            Assert.That(world.Big.Passives.SenseHalfSizePx.X, Is.GreaterThan(0f));
            Assert.That(GearWorld.Of("tank", Hall).Big.Passives.SenseHalfSizePx.X, Is.EqualTo(0f));
        }

        [Test]
        public void ModAtTheRestSiteHealsAndShieldsLikeInTheField()
        {
            BrotherLoadout loadout = LoadoutService.CreateStart(TestContent.Db, BrotherId.Big, TestContent.Class);
            loadout.Health = 20f;
            Assert.That(LoadoutService.AddMod(TestContent.Db, loadout, "hp"), Is.True);
            Assert.That(loadout.Health, Is.EqualTo(20f + GearWorld.ModValue("hp", "healNow")));
            Assert.That(LoadoutService.AddMod(TestContent.Db, loadout, "hp"), Is.False);
            LoadoutService.AddMod(TestContent.Db, loadout, "shield");
            Assert.That(loadout.Shield, Is.EqualTo(GearWorld.ModValue("shield", "shield")));
            Assert.That(loadout.Mods.Count, Is.EqualTo(2));
        }

        private static TestWorld With(string mod, out Player player, float hurt = 0f)
        {
            TestWorld world = GearWorld.Of("tank", Hall);
            player = world.Big;
            if (hurt > 0f)
            {
                HealService.Initialize(player, player.MaxHealth - hurt, player.MaxHealth);
            }

            GearWorld.Install(world, player, mod);
            return world;
        }

        private static void Kill(TestWorld world, HitFlags flags)
        {
            Npc victim = GearWorld.AddNpc(world, TestContent.Brawler, world.Big.Pos + Vec2.Right * 300f);
            world.Hit(victim, 100000f, SourceSide.Brother, flags, world.Big.Id);
        }
    }
}
