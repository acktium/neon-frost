using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.Weapons;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Weapons
{
    /// <summary>Prüft, was jedes Waffenverhalten von den anderen unterscheidet.</summary>
    public sealed class AttackBlockTests
    {
        private static readonly CombatTuning Combat = TestContent.Db.Tuning.Combat;

        /// <summary>Lässt alle Figuren kämpfen, damit kein Überraschungsfaktor die Zahlen verschiebt.</summary>
        private static void Alert(TestWorld world)
        {
            foreach (Npc npc in world.Floor.Npcs)
            {
                world.MakeFight(npc, world.Big);
                npc.Health = 10000f;
                npc.Brain.ReactionLeft = 100f;
            }
        }

        private static float[] DamageByTarget(TestWorld world)
        {
            return world.Floor.Npcs.Select(npc => Range.HitsBy(world, npc.Id).Sum(e => e.Amount)).ToArray();
        }

        private static void ShootOnce(TestWorld world, Vec2 aim, int extraSteps = 2)
        {
            int before = world.CountEvents(SimEventKind.Shot);
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Shot) > before, 2f, Inputs.AimAt(aim, Buttons.Fire)), Is.True);
            world.Step(extraSteps, Inputs.AimAt(aim));
        }

        [Test]
        public void BeamHitsTheNearestInOrderEachWeakerAndOnlySoMany()
        {
            TestWorld world = Range.With("railgun", "################", "#A..n.n.n.n....#", "################");
            Alert(world);
            ShootOnce(world, world.Spot('A') + Vec2.Right * 100f);
            float[] damage = DamageByTarget(world);
            Assert.That(damage[0], Is.EqualTo(110f * 1f).Within(0.1f), "Kennwert der Waffe: 110 Schaden gegen Fleisch.");
            Assert.That(damage[1], Is.EqualTo(damage[0] * 0.6f).Within(0.1f));
            Assert.That(damage[2], Is.EqualTo(damage[1] * 0.6f).Within(0.1f));
            Assert.That(damage[3], Is.EqualTo(0f));
        }

        [Test]
        public void BeamPassesWallsWeakenedAndSparesBrotherAndBystander()
        {
            TestWorld world = Range.With("railgun", "################", "#A.B.u.X.n.....#", "################");
            Alert(world);
            world.Floor.NpcList[0].Brain.Mood = NpcMood.Calm;
            world.Floor.NpcList[0].Brain.TargetId = 0;
            float before = world.Small.Health;
            ShootOnce(world, world.Spot('n'));
            float[] damage = DamageByTarget(world);
            Assert.That(damage[0], Is.EqualTo(0f), "Unbeteiligte bleiben verschont.");
            Assert.That(damage[1], Is.EqualTo(110f * 0.6f).Within(0.1f));
            Assert.That(world.Small.Health, Is.EqualTo(before));
        }

        [Test]
        public void ChainJumpsToEachTargetOnceAndGetsWeaker()
        {
            TestWorld world = Range.With("tesla", "################", "#A...n..n..n...#", "################");
            Alert(world);
            ShootOnce(world, world.Spot('A') + Vec2.Right * 100f, extraSteps: 1);
            float[] damage = DamageByTarget(world);
            Assert.That(damage[0], Is.GreaterThan(0f));
            Assert.That(damage[1], Is.EqualTo(damage[0] * 0.8f).Within(0.01f));
            Assert.That(damage[2], Is.EqualTo(damage[1] * 0.8f).Within(0.01f));
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(3));
            Assert.That(world.CountEvents(SimEventKind.Beam), Is.EqualTo(3));
        }

        [Test]
        public void ChainNeedsSightAndShowsItsMiss()
        {
            TestWorld world = Range.With("tesla", "################", "#A..X.n........#", "################");
            ShootOnce(world, world.Spot('n'));
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(0));
            SimEvent beam = world.Events.Single(e => e.Kind == SimEventKind.Beam);
            Assert.That(beam.TargetId, Is.EqualTo(0));
            Assert.That(beam.Pos.X + beam.Dir.X, Is.LessThanOrEqualTo(4 * 48f), "Der Blitz endet an der Wand.");
        }

        [Test]
        public void FlamesAreWeakerAtTheEndAndBurnButLeaveDoorsAlone()
        {
            float near = FirstFlameHit(35f);
            float far = FirstFlameHit(150f);
            Assert.That(far, Is.LessThan(near * 0.7f));

            TestWorld door = Range.With("flamer", "##########", "#A.D.....#", "##########");
            float health = door.Floor.Map.HealthAt(3, 1);
            door.Step(60, Inputs.AimAt(door.Spot('A') + Vec2.Right * 200f, Buttons.Fire));
            Assert.That(door.Floor.Map.HealthAt(3, 1), Is.EqualTo(health));
        }

        private static float FirstFlameHit(float distance)
        {
            TestWorld world = Range.With("flamer");
            world.MakeFight(world.Npc, world.Big);
            Range.AttackPinned(world, "flamer", world.Npc, distance, 3f, () => Range.HitsBy(world, world.Npc.Id).Any());
            Assert.That(world.Npc.Status.Has(StatusKind.Burning), Is.True);
            return Range.HitsBy(world, world.Npc.Id).First().Amount;
        }

        [Test]
        public void GrenadeFliesOverHeadsBouncesAndExplodesOnce()
        {
            TestWorld world = Range.With("launcher", "################", "#A..n.X........#", "#.....X........#", "################");
            ShootOnce(world, world.Spot('A') + Vec2.Right * 100f, extraSteps: 0);
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Deflected) > 0, 2f), Is.True, "Sie prallt ab.");
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(0), "Der Gegner am Weg hielt sie nicht auf.");
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Explosion) > 0, 2f), Is.True);
            world.Step(60);
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
        }

        [Test]
        public void GrenadeWithoutBouncesLeftExplodesAtTheWall()
        {
            TestWorld world = Range.With("launcher", "##########", "#A.X.....#", "##########");
            ShootOnce(world, world.Spot('A') + Vec2.Right * 100f, extraSteps: 0);
            world.StepUntil(() => world.Floor.Projectiles.Count > 0, 0.1f);
            world.Floor.ProjectileList[0].State.BouncesLeft = 0;
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Explosion) > 0, 0.5f), Is.True);
        }

        [Test]
        public void RocketHurtsOnlyThroughItsExplosion()
        {
            TestWorld world = Range.With("rocket", "##########", "#A...n...#", "#........#", "##########");
            Alert(world);
            ShootOnce(world, world.Spot('n'), extraSteps: 60);
            SimEvent hit = Range.HitsBy(world, world.Npc.Id).Single(e => (e.Flags & HitFlags.OverTime) == 0);
            Assert.That((hit.Flags & HitFlags.Explosion) != 0, Is.True);
            Assert.That(hit.Amount, Is.EqualTo(88f).Within(5f), "Kennwert der Waffe, einmal und nicht doppelt.");
        }

        [Test]
        public void PiercingBulletHitsEveryBodyOnce()
        {
            TestWorld world = Range.With("rifle", "################", "#A..n..n..n....#", "################");
            Alert(world);
            ShootOnce(world, world.Spot('A') + Vec2.Right * 100f, extraSteps: 40);
            Assert.That(world.Floor.Npcs.Select(npc => Range.HitsBy(world, npc.Id).Count()), Is.EqualTo(new[] { 1, 1, 1 }));
        }

        [Test]
        public void SawBladeBouncesAndCutsThrough()
        {
            TestWorld world = Range.With("ricochet", "##########", "#A..n....X", "##########");
            Alert(world);
            ShootOnce(world, world.Spot('A') + Vec2.Right * 100f, extraSteps: 60);
            Assert.That(Range.HitsBy(world, world.Npc.Id).Count(), Is.EqualTo(1));
            Assert.That(world.CountEvents(SimEventKind.Deflected), Is.GreaterThan(0));
        }

        [Test]
        public void ShotgunPelletsScatterAndPushBack()
        {
            TestWorld world = Range.With("shotgun");
            Alert(world);
            float start = world.Big.Pos.X;
            float before = world.Npc.Pos.X;
            ShootOnce(world, world.Npc.Pos, extraSteps: 30);
            Assert.That(world.Npc.Pos.X, Is.GreaterThan(before + 10f));
            Assert.That(world.Big.Pos.X, Is.LessThan(start), "Der Rückschlag schiebt auch den Schützen.");
        }

        [Test]
        public void ChainsawOverheatsRestsAndFistsHelpOut()
        {
            TestWorld world = Range.With("chainsaw");
            Attack saw = TestContent.Blocks.Weapon("chainsaw").Attack;
            PlayerCommand cut = Inputs.AimAt(world.Spot('n'), Buttons.Melee);
            Assert.That(world.StepUntil(() => world.Big.Weapons.HeatLock > 0f, saw.HeatSeconds + 0.5f, cut), Is.True);
            Assert.That(world.Floor.Time, Is.EqualTo(saw.HeatSeconds).Within(0.15f));
            world.Step(40, cut);
            Assert.That(LastSwing(world), Is.EqualTo(TestContent.Db.Tuning.Player.UnarmedWeapon));
            Assert.That(world.StepUntil(() => world.Big.Weapons.HeatLock <= 0f, saw.HeatLockSeconds, cut), Is.True);
            world.Step(40, cut);
            Assert.That(LastSwing(world), Is.EqualTo("chainsaw"));
        }

        private static string LastSwing(TestWorld world)
        {
            return world.Events.Last(e => e.Kind == SimEventKind.Swing && e.SourceId == world.Big.Id).Key;
        }

        [Test]
        public void ChainsawCoolsOnlyWhileReleased()
        {
            TestWorld world = Range.With("chainsaw");
            world.Step(60, Inputs.AimAt(world.Spot('n'), Buttons.Melee));
            float hot = world.Big.Weapons.Heat;
            Assert.That(hot, Is.GreaterThan(0.5f));
            world.Step(30);
            Assert.That(world.Big.Weapons.Heat, Is.EqualTo(hot - 0.5f * TestContent.Blocks.Weapon("chainsaw").Attack.HeatCoolPerSecond)
                .Within(0.05f));
        }

        [Test]
        public void SpinUpHoldsWhileFiringAndDecaysAfterwards()
        {
            TestWorld world = Range.With("minigun");
            Attack attack = TestContent.Blocks.Weapon("minigun").Attack;
            PlayerCommand fire = Inputs.AimAt(world.Spot('n'), Buttons.Fire);
            world.Step((int)(attack.ChargeSeconds * Sim.TickRate) - 2, fire);
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.EqualTo(0));
            Assert.That(world.Big.Motion.WeaponSpeedFactor, Is.EqualTo(attack.ChargeSpeedFactor), "Anlaufen macht langsam.");
            world.Step(60, fire);
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.GreaterThan(10));
            world.Step(60);
            Assert.That(world.Big.Weapons.Charge, Is.EqualTo(0f));
            Assert.That(world.Big.Motion.WeaponSpeedFactor, Is.EqualTo(1f));
        }

        [TestCase("fist", false)]
        [TestCase("hammer", true)]
        public void OnlyToolsBreakWalls(string weapon, bool breaks)
        {
            TestWorld world = Range.With(weapon, "##########", "#..A#....#", "##########");
            world.Step(300, Inputs.AimAt(world.Spot('A') + Vec2.Right * 100f, Buttons.Melee));
            Assert.That(world.Floor.Map.IsSolid(4, 1), Is.EqualTo(!breaks));
        }

        [TestCase("pistol", 'D', true)]
        [TestCase("pistol", 'L', false)]
        [TestCase("shotgun", 'L', true)]
        [TestCase("rocket", '#', true)]
        [TestCase("rocket", 'X', false)]
        [TestCase("smg", '#', false)]
        public void BulletsOpenOnlyWhatTheyShould(string weapon, char tile, bool breaks)
        {
            TestWorld world = Range.With(weapon, "############", "#.A...." + tile + "...#", "############");
            for (int i = 0; i < 600; i++)
            {
                world.Big.Weapons.Active.Magazine = world.Big.Weapons.Active.Def.MagazineSize;
                world.Big.InvulnerableLeft = 1f;
                world.Step(1, Inputs.AimAt(world.Spot('A') + Vec2.Right * 200f, Buttons.Fire));
            }

            Assert.That(world.Floor.Map.IsSolid(7, 1), Is.EqualTo(!breaks));
        }

        [Test]
        public void SwingHitsOnlyTheNearestProp()
        {
            TestWorld world = Range.With("hammer", "##########", "#..Ac....#", "#...c....#", "##########");
            world.Step(1, Inputs.AimAt(world.Spot('A') + Vec2.Right * 100f, pressed: Buttons.Melee));
            Assert.That(world.Floor.PropList.Count(prop => prop.Def.Id == "crate" && prop.Health < prop.Def.Health), Is.EqualTo(1));
        }

        [Test]
        public void BladeThrowsBulletsBackAndTheyBelongToTheBrother()
        {
            TestWorld world = Range.With("katana", "################", "#A.......s.....#", "################");
            Npc shooter = world.Npc;
            world.MakeFight(shooter, world.Big);
            Assert.That(world.StepUntil(() => world.Floor.Projectiles.Count > 0, 6f), Is.True);
            float health = world.Big.Health;
            Projectile bullet = world.Floor.Projectiles[0];
            Assert.That(world.StepUntil(() =>
            {
                // Der Schwung soll laufen, wenn die Kugel kommt; geprüft wird die Klinge, nicht das Taktgefühl.
                world.Big.Weapons.SwingLeft = 0.1f;
                return bullet.State.IsDeflected || bullet.Removed;
            }, 4f, Inputs.AimAt(shooter.Pos, Buttons.Melee)), Is.True);
            if (!bullet.State.IsDeflected)
            {
                Assert.Fail("Die Klinge im Schwung ließ die Kugel durch.");
            }

            Assert.That(bullet.State.SourceId, Is.EqualTo(world.Big.Id));
            Assert.That(bullet.Velocity.X, Is.GreaterThan(0f));
            Assert.That(world.Big.Health, Is.EqualTo(health));
        }
    }
}
