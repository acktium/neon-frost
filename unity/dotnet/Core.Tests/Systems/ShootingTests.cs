using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Systems
{
    /// <summary>Prüft Feuerrate, Magazin, Nachladen und den Flug der Geschosse.</summary>
    public sealed class ShootingTests
    {
        private static readonly string[] Range = { "#################", "#A.....u........#", "#################" };

        // 7 Schuss je Sekunde gehen nicht glatt in 60 Schritte auf: Ohne Übertrag des Restes wären es nur 6,7.
        [Test]
        public void FireRateIsExactOverManyShots()
        {
            MemoryContentSource source = TestContent.CreateSource();
            string path = "weapons/" + TestContent.Gun + ".json";
            source.With(path, source.ReadText(path).Replace("\"attacksPerSecond\": 10", "\"attacksPerSecond\": 7"));
            var world = new TestWorld(new TestMap("#################", "#A..............#", "#################"),
                content: ContentLoader.Load(source).Db);
            WeaponSlot gun = world.Big.Weapons.Active;
            const int seconds = 6;
            for (int i = 0; i < seconds * Sim.TickRate; i++)
            {
                gun.Magazine = gun.Def.MagazineSize;
                world.Step(1, Inputs.AimAt(world.Spot('A') + Vec2.Right * 200f, held: Buttons.Fire));
            }

            Assert.That(world.CountEvents(SimEventKind.Shot), Is.EqualTo(seconds * gun.Def.AttacksPerSecond).Within(1));
        }

        [Test]
        public void EmptyMagazineReloadsAtOnceAndPartialOneAfterADelay()
        {
            var world = new TestWorld(Range);
            WeaponSlot gun = world.Big.Weapons.Active;
            PlayerCommand fire = Inputs.AimAt(world.Spot('u'), held: Buttons.Fire);
            Assert.That(world.StepUntil(() => gun.Magazine == 0, 2f, fire), Is.True);
            world.Step();
            Assert.That(gun.IsReloading, Is.True);
            Assert.That(gun.ReloadTotal, Is.EqualTo(gun.Def.ReloadSeconds));
            Assert.That(world.StepUntil(() => gun.Magazine == gun.Def.MagazineSize, gun.Def.ReloadSeconds + 0.05f), Is.True);

            world.Step(1, Inputs.AimAt(world.Spot('u'), pressed: Buttons.Fire));
            Assert.That(gun.Magazine, Is.EqualTo(gun.Def.MagazineSize - 1));
            float delay = world.Context.Tuning.Player.AutoReloadDelaySeconds;
            world.Step((int)((delay - 0.1f) * Sim.TickRate));
            Assert.That(gun.IsReloading, Is.False);
            world.Step(12);
            Assert.That(gun.IsReloading, Is.True);
            Assert.That(gun.ReloadTotal, Is.EqualTo(gun.Def.ReloadSeconds * world.Context.Tuning.Player.PartialReloadFactor).Within(1e-4f));
        }

        [Test]
        public void ReloadBelongsToTheWeaponAndPausesWhileTheOtherIsInHand()
        {
            var world = new TestWorld(Range);
            WeaponSlot gun = world.Big.Weapons.Active;
            gun.Magazine = 0;
            world.Step(20);
            float left = gun.ReloadLeft;
            Assert.That(left, Is.GreaterThan(0f));
            world.Step(1, Inputs.Press(Buttons.SwitchGun));
            Assert.That(world.Big.Weapons.Active, Is.Not.SameAs(gun));
            left = gun.ReloadLeft;
            world.Step(60);
            Assert.That(gun.ReloadLeft, Is.EqualTo(left));
        }

        [Test]
        public void ReserveIsUsedUpAndThenTheWeaponOnlyClicks()
        {
            var world = new TestWorld(Range);
            world.Step(1, Inputs.Press(Buttons.SwitchGun));
            WeaponSlot gun = world.Big.Weapons.Active;
            int all = gun.Magazine + gun.Reserve;
            world.Step(600, Inputs.AimAt(world.Spot('u'), held: Buttons.Fire));
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.EqualTo(all));
            world.Step(1, Inputs.AimAt(world.Spot('u'), pressed: Buttons.Fire));
            Assert.That(world.CountEvents(SimEventKind.EmptyClick), Is.EqualTo(1));
        }

        [Test]
        public void BulletHitsTheFirstBodyOnItsWayAndCarriesItsWeapon()
        {
            var world = new TestWorld("#################", "#A.....u....u...#", "#################");
            world.Step(1, Inputs.AimAt(world.Spot('u'), pressed: Buttons.Fire));
            world.Step(1, Inputs.Press(Buttons.SwitchGun));
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Hit) > 0, 1f), Is.True);
            SimEvent hit = world.Events.First(simEvent => simEvent.Kind == SimEventKind.Hit);
            Assert.That(hit.TargetId, Is.EqualTo(world.Floor.Npcs[0].Id));
            Assert.That(hit.SourceId, Is.EqualTo(world.Big.Id));
        }

        [Test]
        public void FastBulletNeverSkipsAThinWall()
        {
            var world = new TestWorld("##########", "#A..X..u.#", "##########");
            world.Step(1, Inputs.AimAt(world.Spot('u'), pressed: Buttons.Fire));
            world.Step(1);
            Projectile bullet = world.Floor.Projectiles[0];
            bullet.Velocity = Vec2.Right * 20000f;
            bullet.State.RangeLeft = 20000f;
            world.Step(1);
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(0));
            Assert.That(world.CountEvents(SimEventKind.Impact), Is.EqualTo(1));
        }

        [Test]
        public void BouncingBulletComesBackFromTheWall()
        {
            var world = new TestWorld("##########", "#A..X....#", "##########");
            world.Step(1, Inputs.Press(Buttons.SwitchGun));
            world.Step(1, Inputs.AimAt(world.Spot('A') + Vec2.Right * 300f, pressed: Buttons.Fire));
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Deflected) == 1, 1f), Is.True);
            Assert.That(world.Floor.Projectiles[0].Velocity.X, Is.LessThan(0f));
        }

        [Test]
        public void MeleeHitsOnlyInsideItsArcAndReach()
        {
            var world = new TestWorld("##########", "#uAu..u..#", "#.....####", "#.....#", "#.....#", "#.....#");
            world.Step(10, Inputs.AimAt(world.Spot('A') + Vec2.Right * 100f, pressed: Buttons.Melee));
            Assert.That(world.CountEvents(SimEventKind.Swing), Is.EqualTo(1));
            int[] hit = world.Events.Where(simEvent => simEvent.Kind == SimEventKind.Hit).Select(simEvent => simEvent.TargetId).ToArray();
            Assert.That(hit, Is.EqualTo(new[] { world.Floor.Npcs[1].Id }), "Hinter ihm und zu weit weg bleibt verschont.");
        }

        [Test]
        public void WindowBreaksFromOneBullet()
        {
            var world = new TestWorld("##########", "#A..W....#", "##########");
            world.Step(30, Inputs.AimAt(world.Spot('A') + Vec2.Right * 300f, pressed: Buttons.Fire));
            SimEvent change = world.Events.Single(simEvent => simEvent.Kind == SimEventKind.TileChanged);
            Assert.That(change.TargetId, Is.EqualTo(1), "Hier zersprang Glas; eine Tür oder Wand meldet 0.");
            Assert.That(world.Floor.Map.IsSolid(4, 1), Is.False);
        }

        [Test]
        public void BulletsPassThroughARollingBrother()
        {
            var world = new TestWorld("############", "#A...B.....#", "#..........#", "#..........#", "############");
            world.Step(1, Inputs.AimAt(world.Spot('B'), pressed: Buttons.Fire));
            world.StepUntil(() => world.Floor.Projectiles.Count > 0 && world.Floor.Projectiles[0].Pos.X > world.Small.Pos.X - 40f, 1f);
            world.Step(12, default, Inputs.Press(Buttons.Dodge, Vec2.Right));
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(0));
        }

        [Test]
        public void WithoutAStickTheAimAssistFindsTheEnemyAheadAndOffMeansOff()
        {
            string[] map = { "##########", "#A.......#", "#....n...#", "#........#", "##########" };
            var world = new TestWorld(map);
            world.Step(1, Inputs.Walk(Vec2.Right));
            Assert.That(world.Big.Input.AimTargetId, Is.EqualTo(world.Npc.Id));

            var without = new TestWorld(new TestMap(map), options: new RunOptions(aimAssistFactor: 0f));
            without.Step(1, Inputs.Walk(Vec2.Right));
            Assert.That(without.Big.Input.AimTargetId, Is.EqualTo(0));
            Assert.That(without.Big.Facing, Is.EqualTo(Vec2.Right));
        }
    }
}
