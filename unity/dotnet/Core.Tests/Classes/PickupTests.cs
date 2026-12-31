using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Prüft Aufheben und Kaufen: Tausch, Munition, Preise, und dass Wirkungsloses liegen bleibt.</summary>
    public sealed class PickupTests
    {
        private static readonly string[] Hall = { "############", "#..........#", "#A.........#", "#..........#", "############" };

        [Test]
        public void ThirdGunSwapsAndTheOldOneKeepsItsAmmo()
        {
            var world = new TestWorld(Hall);
            WeaponSlot old = world.Big.Weapons.Active;
            old.Magazine = 3;
            Take(world, "shotgun");
            Assert.That(world.Big.Weapons.Guns.Count, Is.EqualTo(WeaponState.MaxGuns));
            Assert.That(world.Big.Weapons.Active.Def.Id, Is.EqualTo("shotgun"));
            Pickup dropped = world.Floor.PickupList.Single();
            Assert.That(dropped.Item, Is.EqualTo(old.Def.Id));
            Assert.That(dropped.Magazine, Is.EqualTo(3));

            Press(world);
            Assert.That(world.Big.Weapons.Active.Def.Id, Is.EqualTo(old.Def.Id));
            Assert.That(world.Big.Weapons.Active.Magazine, Is.EqualTo(3));
        }

        [Test]
        public void SameEndlessGunAndSameMeleeStayOnTheGround()
        {
            var world = new TestWorld(Hall);
            Take(world, TestContent.Gun);
            Take(world, TestContent.Club);
            Assert.That(world.Floor.PickupList.Count, Is.EqualTo(2));
            Assert.That(world.CountEvents(SimEventKind.Refused), Is.EqualTo(2));
        }

        [Test]
        public void SameGunGivesAmmoOnlyUpToTwiceTheReserve()
        {
            var world = new TestWorld(Hall);
            WeaponSlot gun = world.Big.Weapons.GunList[1];
            Assert.That(gun.Magazine + gun.Reserve, Is.EqualTo(gun.Def.MaxAmmo), "Eine neue Waffe hat maxAmmo samt Magazin.");
            Take(world, TestContent.BouncingGun);
            Assert.That(gun.Magazine + gun.Reserve, Is.EqualTo(gun.Def.MaxAmmo * 2));
            Take(world, TestContent.BouncingGun);
            Assert.That(world.Floor.PickupList.Count, Is.EqualTo(1), "Voll: Die Waffe bleibt liegen.");
        }

        [Test]
        public void TooExpensiveCostsNothingAndPaidGoodsAreCharged()
        {
            var world = new TestWorld(Hall);
            world.Context.Run.Credits = 10;
            Put(world, "medkit").PriceCredits = 30;
            Press(world);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(10));
            Assert.That(world.Floor.PickupList.Count, Is.EqualTo(1));
            world.Context.Run.Credits = 50;
            int price = CreditService.PriceOf(world.Floor, world.Floor.PickupList[0]);
            int before = world.Big.Inventory.CountOf("medkit");
            Press(world);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(50 - price));
            Assert.That(world.Big.Inventory.CountOf("medkit"), Is.EqualTo(before + 1));
        }

        [Test]
        public void ModIsNeverInstalledTwice()
        {
            var world = new TestWorld(Hall);
            Put(world, PickupKeys.Mod).Mod = "hp";
            Press(world);
            float health = world.Big.MaxHealth;
            world.Context.Run.Credits = 500;
            Pickup second = Put(world, PickupKeys.Mod);
            second.Mod = "hp";
            second.PriceCredits = 100;
            Press(world);
            Assert.That(world.Big.Mods.Mods.Count(mod => mod == "hp"), Is.EqualTo(1));
            Assert.That(world.Big.MaxHealth, Is.EqualTo(health));
            Assert.That(world.Context.Run.Credits, Is.EqualTo(500));
            Assert.That(world.CountEvents(SimEventKind.ModInstalled), Is.EqualTo(1));
        }

        [Test]
        public void LooseCreditsFlyToTheBrotherAfterAMoment()
        {
            var world = new TestWorld(Hall);
            float range = world.Context.Tuning.Loot.CreditMagnetRangePx;
            Put(world, PickupKeys.Credits, world.Big.Pos + Vec2.Right * (range * 0.8f)).Amount = 20;
            Put(world, PickupKeys.Credits, world.Big.Pos + Vec2.Right * (range * 2f)).Amount = 20;
            int before = world.Context.Run.Credits;
            world.Step(5);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(before));
            world.Step(60);
            Assert.That(world.Context.Run.Credits, Is.GreaterThan(before));
            Assert.That(world.Floor.PickupList.Count, Is.EqualTo(1));
        }

        [Test]
        public void SmallFindsKeepTheMagnetBonus()
        {
            TestWorld world = GearWorld.Of("tank", Hall);
            GearWorld.Install(world, world.Big, "magnet");
            int before = world.Context.Run.Credits;
            for (int i = 0; i < 20; i++)
            {
                Put(world, PickupKeys.Credits).Amount = 1;
                world.Step();
            }

            float gain = PlayerStats.Of(world.Context, world.Big, Stat.CreditGain, 1f);
            Assert.That(world.Context.Run.Credits - before, Is.EqualTo(20 * gain).Within(1f));
        }

        [Test]
        public void AmmoStaysWhenEveryGunIsFull()
        {
            var world = new TestWorld(Hall);
            WeaponSlot gun = world.Big.Weapons.GunList[1];
            gun.Reserve = 0;
            Put(world, PickupKeys.Ammo);
            world.Step();
            Assert.That(gun.Reserve, Is.GreaterThan(0));
            gun.Reserve = gun.Def.MaxAmmo * 2;
            Put(world, PickupKeys.Ammo);
            world.Step(30);
            Assert.That(world.Floor.PickupList.Count, Is.EqualTo(1));
        }

        private static Pickup Put(TestWorld world, string item, Vec2? pos = null)
        {
            Vec2 place = pos ?? world.Big.Pos;
            var pickup = new Pickup(world.Floor.NextId(), item) { Pos = place, PrevPos = place };
            world.Floor.PickupList.Add(pickup);
            return pickup;
        }

        private static void Take(TestWorld world, string item)
        {
            Put(world, item, world.Big.Pos + Vec2.Right * (5f - world.Floor.PickupList.Count));
            Press(world);
        }

        private static void Press(TestWorld world)
        {
            world.Step(1, Inputs.Press(Buttons.Interact));
        }
    }
}
