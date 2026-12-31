using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Classes;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Weapons
{
    /// <summary>
    /// Hält fest, was der Kampf mit der Python-Vorlage gemeinsam hat: Explosionen an Wänden und Dingen, Zucken, Trefferfläche,
    /// Betäubungspfeil, Schock und Hinterhalt. Die erwarteten Zahlen sind die der Vorlage.
    /// </summary>
    public sealed class CombatParityTests
    {
        private static readonly CombatTuning Combat = TestContent.Db.Tuning.Combat;
        private static readonly string[] Room =
        {
            "##############", "#A.......B...#", "#......u.....#", "#............#", "##############"
        };

        private static HitResult Strike(TestWorld world, Npc target, string weapon, float knockback = -1f)
        {
            WeaponDef def = TestContent.Db.Weapons[weapon];
            return DamageService.Apply(world.Context, target, new HitRequest
            {
                SourceId = world.Big.Id, Side = SourceSide.Brother, Damage = def.Damage, Type = def.DamageType, Pos = target.Pos,
                Direction = Vec2.Right, Knockback = knockback < 0f ? def.KnockbackPxPerSecond : knockback,
                Flags = def.Kind == WeaponKind.Melee ? HitFlags.Melee : HitFlags.None, Weapon = def
            });
        }

        private static void Explode(TestWorld world, Vec2 pos, float radius, float damage)
        {
            ZoneService.Explode(world.Context, new BlastRequest { Pos = pos, Radius = radius, Damage = damage, Side = SourceSide.World });
            int before = world.CountEvents(SimEventKind.Explosion);
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Explosion) > before, 0.2f), Is.True);
        }

        [Test]
        public void SteelProtectsPropsFromABlast()
        {
            var world = new TestWorld("##########", "#A.X.c...#", "#..X.o...#", "#..X.....#", "##########");
            Explode(world, world.Spot('A') + Vec2.Right * 60f, 200f, 100f);
            foreach (Prop prop in world.Floor.PropList.Where(prop => prop.Def.Id == "crate" || prop.Def.Id == "barrel"))
            {
                Assert.That(prop.Health, Is.EqualTo(prop.Def.Health), prop.Def.Id);
                Assert.That(prop.State.FuseLeft, Is.EqualTo(0f), prop.Def.Id);
            }
        }

        [TestCase(0f)]
        [TestCase(60f)]
        [TestCase(110f)]
        [TestCase(120f)]
        public void BlastOnPropsFadesToNothingAndReachesAShortWayBeyond(float distance)
        {
            var world = new TestWorld("##############", "#A...........#", "#............#", "##############");
            Prop prop = GearWorld.AddProp(world, "crate", world.Spot('A') + Vec2.Right * 300f);
            Vec2 pos = new Vec2(prop.Body.X - distance, prop.Body.Center.Y);
            Explode(world, pos, 100f, 4f);
            float expected = distance > 116f ? 0f : 4f * (1f - distance / 140f) * 1.5f;
            Assert.That(prop.Def.Health - prop.Health, Is.EqualTo(expected).Within(0.02f));
        }

        [TestCase(5f, true)]
        [TestCase(14f, false)]
        public void BlastBreaksDoorsAndWallsALittleBeyondItsRadius(float gap, bool isHit)
        {
            var world = new TestWorld("##########", "#A..#....#", "##########");
            RectF wall = world.Floor.Map.RectOf(4, 1);
            float whole = world.Floor.Map.HealthAt(4, 1);
            Explode(world, new Vec2(wall.X - 50f - gap, wall.Center.Y), 50f, 10f);
            Assert.That(!world.Floor.Map.IsSolid(4, 1) || world.Floor.Map.HealthAt(4, 1) < whole, Is.EqualTo(isHit));
        }

        [Test]
        public void BlastPushesAsHardAtTheEdgeAsInTheMiddle()
        {
            var world = new TestWorld(Room);
            Npc npc = world.Npc;
            npc.Health = 10000f;
            foreach (float distance in new[] { 10f, 100f })
            {
                npc.Knockback = Vec2.Zero;
                Explode(world, npc.Pos - Vec2.Right * distance, 100f, 1000f);
                Assert.That(npc.Knockback.Length, Is.GreaterThan(500f), "Abstand " + distance);
            }
        }

        [Test]
        public void HeavyBlowsStaggerLongerThanLightOnes()
        {
            var world = new TestWorld(Room);
            Npc npc = world.Npc;
            HitResult hammer = Strike(world, npc, "hammer");
            float share = System.MathF.Min(0.2f, hammer.HealthLost / npc.MaxHealth * 0.35f);
            WeaponDef def = TestContent.Db.Weapons["hammer"];
            float push = System.MathF.Min(0.08f, def.KnockbackPxPerSecond / 5000f);
            Assert.That(npc.Status.FlinchLeft, Is.EqualTo(0.07f + share + 0.07f + push).Within(1e-4f));

            npc.Status.FlinchGapLeft = 0f;
            npc.Brain.Mood = NpcMood.Combat;
            npc.Health = npc.MaxHealth = 10f;
            DamageService.Apply(world.Context, npc, new HitRequest
            {
                Damage = 9f, SourceId = world.Big.Id, Side = SourceSide.Brother, Flags = HitFlags.Melee, Knockback = 1000f, Pos = npc.Pos
            });
            Assert.That(npc.Status.FlinchLeft, Is.EqualTo(0.07f + 0.2f + 0.07f + 0.08f).Within(1e-4f), "Nur das Leben ist gedeckelt.");
        }

        [TestCase(0f, 27f, true)]
        [TestCase(0f, 32f, false)]
        [TestCase(1f, 27f, false)]
        public void BodiesAreTallerThanWideForBullets(float sideways, float offset, bool isHit)
        {
            var world = new TestWorld(Room);
            Npc npc = world.Npc;
            Vec2 across = sideways > 0f ? Vec2.Right : Vec2.Down;
            Vec2 along = sideways > 0f ? Vec2.Down : Vec2.Right;
            Projectile bullet = GearWorld.EnemyBullet(world, npc.Pos + across * offset - along * 60f, along * 600f);
            bullet.State.Side = SourceSide.Brother;
            bullet.State.SourceId = world.Big.Id;
            world.Step(12);
            Assert.That(npc.Radius + 4f, Is.EqualTo(18f));
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Hit && e.TargetId == npc.Id), Is.EqualTo(isHit));
        }

        private static SimEvent ShootAt(TestWorld world, Npc target)
        {
            Assert.That(world.StepUntil(() => Range.HitsBy(world, target.Id).Any(), 2f, Inputs.AimAt(target.Pos, Buttons.Fire)), Is.True);
            return Range.HitsBy(world, target.Id).First();
        }

        [Test]
        public void DartDoesNoDamageAndTheSleeperCallsNobody()
        {
            TestWorld world = Range.With("tranq");
            Npc guard = GearWorld.AddNpc(world, "guard", world.Spot('A') + new Vec2(120f, -60f));
            float health = guard.Health;
            ShootAt(world, guard);
            world.Step(3);
            Assert.That(guard.Status.Has(StatusKind.Asleep), Is.True);
            Assert.That(guard.Health, Is.EqualTo(health));
            Assert.That(guard.Brain.Mood, Is.Not.EqualTo(NpcMood.Combat));
            Assert.That(guard.Brain.CallLeft, Is.EqualTo(0f));
        }

        [Test]
        public void DartIsResistedByRobotsWhoNoticeTheShooter()
        {
            TestWorld world = Range.With("tranq");
            Npc robot = GearWorld.AddNpc(world, "elfbot", world.Spot('A') + new Vec2(120f, -60f));
            Assert.That((ShootAt(world, robot).Flags & HitFlags.Immune) != 0, Is.True);
            Assert.That(robot.Status.Has(StatusKind.Asleep), Is.False);
            Assert.That(robot.Health, Is.EqualTo(robot.MaxHealth));
            Assert.That(robot.Brain.IsProvoked, Is.True);
        }

        [Test]
        public void ShockBatonStunsPeopleByItsOwnTimeAndRobotsLonger()
        {
            var world = new TestWorld(Room);
            Strike(world, world.Npc, "baton");
            Assert.That(world.Npc.Status.Left(StatusKind.Stunned), Is.EqualTo(0.7f).Within(1e-4f));
            Npc robot = GearWorld.AddNpc(world, "elfbot", world.Spot('u') + Vec2.Right * 60f);
            robot.Health = 1000f;
            Strike(world, robot, "baton");
            Assert.That(robot.Status.Left(StatusKind.Stunned), Is.EqualTo(Combat.ShockStunRobotSeconds).Within(1e-4f));
        }

        [TestCase("katana", 3f)]
        [TestCase("fist", 2f)]
        public void KatanaPunishesTheUnawareHarder(string weapon, float expected)
        {
            var world = new TestWorld(Room);
            Npc npc = world.Npc;
            npc.Health = npc.MaxHealth = 10000f;
            WeaponDef def = TestContent.Db.Weapons[weapon];
            float body = Combat.DamageByBody.Factor(def.DamageType, npc.Body);
            Assert.That(Strike(world, npc, weapon).HealthLost, Is.EqualTo(def.Damage * body * expected).Within(0.05f));
            npc.Brain.Mood = NpcMood.Combat;
            Assert.That(Strike(world, npc, weapon).HealthLost, Is.EqualTo(def.Damage * body).Within(0.05f));
        }

        [Test]
        public void NewSnowCannonCarriesItsWholeAmmoIncludingTheMagazine()
        {
            var slot = new WeaponSlot(TestContent.Db.Weapons["snowgun"]);
            Assert.That(slot.Magazine + slot.Reserve, Is.EqualTo(slot.Def.MaxAmmo));
        }
    }
}
