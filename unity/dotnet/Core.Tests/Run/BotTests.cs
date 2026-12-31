using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, was der Bot kann: ausweichen, lohnende Beute holen, um Ecken herum statt durch sie hindurch gehen.</summary>
    public sealed class BotTests
    {
        private static readonly string[] Hall =
        {
            "############", "#..........#", "#..........#", "#..A....1..#", "#..........#", "#..........#", "############"
        };

        private static Projectile Shoot(TestWorld world, Vec2 from, Vec2 velocity, SourceSide side)
        {
            var bullet = new Projectile(world.Floor.NextId()) { Pos = from, PrevPos = from, Velocity = velocity, Radius = 4f };
            bullet.State.Side = side;
            bullet.State.RangeLeft = 1000f;
            world.Floor.ProjectileList.Add(bullet);
            return bullet;
        }

        [Test]
        public void HeStepsOutOfTheWayOfAnEnemyBullet()
        {
            var world = new TestWorld(Hall);
            Assert.That(BotDodge.Adjust(world.Context, world.Big, Vec2.Zero, out bool _), Is.EqualTo(Vec2.Zero));
            Shoot(world, world.Big.Pos + Vec2.Right * 100f, new Vec2(-280f, 0f), SourceSide.Npc);
            Vec2 way = BotDodge.Adjust(world.Context, world.Big, Vec2.Zero, out bool _);
            Assert.That(System.MathF.Abs(way.Y), Is.GreaterThan(0.5f), "Quer zur Flugbahn, nicht mit ihr.");
        }

        [Test]
        public void HeIgnoresTheBulletsOfHisBrother()
        {
            var world = new TestWorld(Hall);
            Shoot(world, world.Big.Pos + Vec2.Right * 100f, new Vec2(-280f, 0f), SourceSide.Brother);
            Assert.That(BotDodge.Adjust(world.Context, world.Big, Vec2.Down, out bool wantsRoll), Is.EqualTo(Vec2.Down));
            Assert.That(wantsRoll, Is.False);
        }

        [Test]
        public void ABetterWeaponIsLootOnlyOnce()
        {
            var world = new TestWorld(Hall);
            WeaponDef[] guns = TestContent.Db.Weapons.All.Where(weapon => weapon.Kind == WeaponKind.Gun).OrderBy(w => w.Tier).ToArray();
            WeaponDef weak = guns.First();
            WeaponDef strong = guns.Last();
            Assert.That(strong.Tier, Is.GreaterThan(weak.Tier));
            var loot = new BotLoot();
            Take(world, weak);
            LootService.Drop(world.Context, strong.Id, world.Spot('1'));
            world.Step();
            Assert.That(loot.Find(world.Context, world.Big)?.Item, Is.EqualTo(strong.Id));

            // Er trug sie schon und gab sie wieder her: Sonst tauschen zwei Brüder dasselbe Stück ohne Ende.
            Take(world, strong);
            loot.Find(world.Context, world.Big);
            Take(world, weak);
            Assert.That(loot.Find(world.Context, world.Big), Is.Null);
        }

        private static void Take(TestWorld world, WeaponDef weapon)
        {
            world.Big.Weapons.GunList.Clear();
            world.Big.Weapons.GunList.Add(new WeaponSlot(weapon));
            world.Big.Weapons.ActiveGun = 0;
        }

        [Test]
        public void TheWayDoesNotEndBehindTheSeamOfTwoWalls()
        {
            // Die Kiste steht in einem zugemauerten Raum. Schräg außen liegt nur der Spalt zwischen zwei Mauerecken; dort käme
            // kein Schuss hindurch, also gibt es keinen Weg.
            var world = new TestWorld("##########", "#A.......#", "#........#", "#...###..#", "#..#c.#..#", "#..####..#", "##########");
            var route = new BotRoute();
            route.Find(world.Context, world.Big, world.Floor.Props[0].Pos);
            Assert.That(route.Exists, Is.False);
        }

        [Test]
        public void ABuildGivesBothBrothersTheSameGear()
        {
            string gun = TestContent.Db.Weapons.All.First(weapon => weapon.Kind == WeaponKind.Gun && weapon.Tier > 1).Id;
            string melee = TestContent.Db.Weapons.All.First(weapon => weapon.Kind == WeaponKind.Melee && weapon.Tier > 1).Id;
            string mod = TestContent.Db.Mods.Ids.First();
            var bot = new BotRun(TestContent.Db, new RunSetup(1UL, "runner", "runner"), new BotBuild(new[] { gun }, melee, new[] { mod }));
            Assert.That(bot.Session.Phase, Is.EqualTo(SessionPhase.Floor));
            foreach (Player player in bot.Session.Floor.Players)
            {
                Assert.That(player.Weapons.Active.Def.Id, Is.EqualTo(gun));
                Assert.That(player.Weapons.Melee.Id, Is.EqualTo(melee));
                Assert.That(player.Mods.Has(mod), Is.True);
            }
        }

        [Test]
        public void AWatcherSeesEveryStepOnce()
        {
            var watcher = new Counter();
            var bot = new BotRun(TestContent.Db, new RunSetup(1UL, "runner", "runner"), null, watcher);
            bot.PlayFloor(100);
            Assert.That(watcher.Before, Is.EqualTo(100));
            Assert.That(watcher.After, Is.EqualTo(100));
        }

        private sealed class Counter : IBotWatcher
        {
            public int Before { get; private set; }
            public int After { get; private set; }

            public void BeforeStep(GameSession session) => Before++;

            public void AfterStep(GameSession session, IReadOnlyList<SimEvent> events) => After++;
        }
    }
}
