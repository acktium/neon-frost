using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Preise und Dienste: Niemand zahlt für nichts, und jeder Preis nennt seine Quellen.</summary>
    public sealed class StationTests
    {
        [Test]
        public void WarePriceNamesAtMostThreeSourcesAndStaysInBounds()
        {
            TestWorld world = RunWorlds.Room(7);
            FloorContext c = world.Context;
            c.Floor.Stations.PriceFactor = c.Tuning.Economy.SavedShopFactor;
            c.Floor.Weather.Sun = 1f;
            string explained = Prices.Ware(new StatSheet(), c, 100).Explain();
            Assert.That(explained, Does.Contain(c.Floor.Def.DistrictName));
            Assert.That(explained, Does.Contain("Händler gerettet"));
            Assert.That(explained, Does.Contain("Sonne"));
            Assert.That(explained.Count(sign => sign == '×'), Is.EqualTo(3));

            EconomyTuning economy = c.Tuning.Economy;
            Assert.That(Prices.OfWare(c, 1), Is.EqualTo(economy.ShopPriceMin));
            Assert.That(Prices.OfWare(c, 100000), Is.EqualTo(economy.ShopPriceMax));
            Assert.That(Prices.OfWare(c, 60) % economy.PriceStepCredits, Is.Zero);
        }

        [Test]
        public void LabelsFollowTheEvent()
        {
            TestWorld world = RunWorlds.Room();
            Pickup ware = AddWare(world, "medkit");
            world.Step();
            int normal = CreditService.PriceOf(world.Floor, ware);
            world.Floor.Stations.PriceFactor = world.Context.Tuning.Economy.SavedShopFactor;
            world.Step();
            Assert.That(CreditService.PriceOf(world.Floor, ware), Is.LessThan(normal));
        }

        [Test]
        public void DocHealsBothAndThenSellsOneChipPerRun()
        {
            TestWorld world = RunWorlds.Room();
            RunState run = world.Context.Run;
            RunWorlds.AddStation(world, "doc", RunWorlds.AddNpc(world, "streetdoc", world.Spot('1')));
            run.Credits = 5000;
            run.Chips = 0;
            world.Hit(world.Small, 20f);
            RunWorlds.Use(world);
            Assert.That(world.Small.Health, Is.EqualTo(world.Small.MaxHealth));
            Assert.That(run.Chips, Is.Zero);

            RunWorlds.Use(world);
            Assert.That(run.Chips, Is.EqualTo(1));
            int credits = run.Credits;
            RunWorlds.Use(world);
            Assert.That(run.Chips, Is.EqualTo(1), "Nur einer je Lauf.");
            Assert.That(run.Credits, Is.EqualTo(credits));
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Refused && e.Key == "stations.chip_sold_out"), Is.True);
        }

        [Test]
        public void NothingIsSoldWithoutCredits()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddStation(world, "bar", RunWorlds.AddNpc(world, "barkeeper", world.Spot('1')));
            world.Context.Run.Credits = 0;
            RunWorlds.Use(world);
            Assert.That(world.Big.Inventory.WineLeft, Is.Zero);
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Refused && e.Key == "stations.no_credits"), Is.True);
        }

        [Test]
        public void WineRefreshesAndDoesNotStack()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddStation(world, "bar", RunWorlds.AddNpc(world, "barkeeper", world.Spot('1')));
            world.Context.Run.Credits = 5000;
            world.Hit(world.Big, 60f);
            RunWorlds.Use(world);
            RunWorlds.Use(world);
            EconomyTuning economy = world.Context.Tuning.Economy;
            Assert.That(world.Big.Inventory.WineLeft, Is.LessThanOrEqualTo(economy.BarWineSeconds));
            Assert.That(world.Big.Inventory.WineDamageFactor, Is.EqualTo(economy.BarWineDamageFactor));
        }

        [Test]
        public void PlatesStopAtTheirLimit()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddStation(world, "armorer", RunWorlds.AddNpc(world, "armorer", world.Spot('1')));
            world.Context.Run.Credits = 50000;
            for (int i = 0; i < 6; i++)
            {
                RunWorlds.Use(world);
            }

            Assert.That(world.Big.Shield, Is.EqualTo(world.Context.Tuning.Economy.PlatesMaxShield).Within(5f));
        }

        [Test]
        public void SellingNeedsASecondGunAndPaysLessThanTheShopAsks()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddStation(world, "shop", RunWorlds.AddNpc(world, "merchant", world.Spot('1')));
            RunState run = world.Context.Run;
            world.Big.Weapons.GunList[0] = new WeaponSlot(world.Context.Content.Weapons["rifle"]);
            int before = run.Credits;
            world.Step(2 * Sim.TickRate, RunWorlds.HoldUse);
            Assert.That(world.Big.Weapons.Guns.Count, Is.EqualTo(1));
            Assert.That(run.Credits - before, Is.GreaterThan(0));
            int asked = Prices.OfWare(world.Context, world.Context.Content.Weapons["rifle"].ShopPriceCredits);
            Assert.That(run.Credits - before, Is.LessThan(asked));

            int after = run.Credits;
            world.Step(2 * Sim.TickRate, RunWorlds.HoldUse);
            Assert.That(world.Big.Weapons.Guns.Count, Is.EqualTo(1), "Die letzte Waffe bleibt.");
            Assert.That(run.Credits, Is.EqualTo(after));
        }

        [Test]
        public void FixerGivesOneJobThenOnlyTalks()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddNpc(world, "thug", world.Spot('2'));
            RunWorlds.AddStation(world, "fixer", RunWorlds.AddNpc(world, "fixer", world.Spot('1')));
            world.Context.Run.Credits = 5000;
            RunWorlds.Use(world);
            Assert.That(world.Floor.Objectives.Count(objective => objective.Def.IsSide), Is.EqualTo(1));
            RunWorlds.Use(world);
            Assert.That(world.Floor.Objectives.Count, Is.EqualTo(1));
            Assert.That(world.Big.Inventory.CountOf(PickupKeys.Keycard), Is.Zero);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(5000));
        }

        [Test]
        public void DealerLaysOutGunsWithAPrice()
        {
            TestWorld world = RunWorlds.Room(3);
            Npc dealer = RunWorlds.AddNpc(world, "dealer", world.Spot('2'));
            Station guns = RunWorlds.AddStation(world, "weaponDealer", dealer, world.Spot('2'), world.Spot('2'), world.Spot('2'));
            world.Step();
            foreach (int id in guns.Offers)
            {
                Pickup offer = world.Floor.FindPickup(id);
                Assert.That(world.Context.Content.Weapons[offer.Item].Kind, Is.EqualTo(WeaponKind.Gun));
                Assert.That(offer.PriceCredits, Is.GreaterThan(0));
            }
        }

        [Test]
        public void VendingMachineDropsSomethingUntilItIsEmpty()
        {
            TestWorld world = RunWorlds.Room();
            Prop machine = RunWorlds.AddProp(world, "vending", world.Spot('1'));
            world.Context.Run.Credits = 100000;
            for (int i = 0; i < 200 && !machine.State.IsUsed; i++)
            {
                RunWorlds.Use(world);
            }

            Assert.That(machine.State.IsUsed, Is.True);
            Assert.That(world.Floor.Pickups.Count, Is.EqualTo(machine.State.UseCount));
        }

        [Test]
        public void AmmoIsSoldUpToTwiceTheReserveWithTheMagazineLikeAnyFind()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddStation(world, "weaponDealer", RunWorlds.AddNpc(world, "dealer", world.Spot('1')));
            WeaponSlot gun = world.Big.Weapons.GunList[0] = new WeaponSlot(world.Context.Content.Weapons["smg"]);
            world.Context.Run.Credits = 5000;
            gun.Reserve = gun.Def.MaxAmmo;
            RunWorlds.Use(world);
            int gained = (int)System.MathF.Round(gun.Def.MaxAmmo * world.Context.Tuning.Economy.AmmoMagazineFraction);
            Assert.That(gun.Reserve, Is.EqualTo(gun.Def.MaxAmmo + gained));

            for (int i = 0; i < 4; i++)
            {
                RunWorlds.Use(world);
            }

            world.Big.Weapons.GunList.RemoveRange(1, world.Big.Weapons.GunList.Count - 1);
            Assert.That(gun.Magazine + gun.Reserve, Is.EqualTo(gun.Def.MaxAmmo * 2));
            int credits = world.Context.Run.Credits;
            RunWorlds.Use(world);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(credits));
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Refused && e.Key == "stations.ammo_full"), Is.True);
        }

        [Test]
        public void TerminalSwitchesNearbyCamerasOff()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddProp(world, "terminal", world.Spot('1'));
            Prop camera = RunWorlds.AddProp(world, "camera", world.Spot('1') + new Math.Vec2(200f, 0f));
            Assert.That(world.StepUntil(() => camera.State.OffLeft > 0f, 5f, RunWorlds.HoldUse), Is.True);
        }

        [Test]
        public void GuardOpensDoorsForABribe()
        {
            var world = new TestWorld(
                "##########",
                "#.A1...L.#",
                "#......###",
                "##########");
            RunWorlds.AddNpc(world, "guard", world.Spot('1'));
            world.Context.Run.Credits = 5000;
            Assert.That(world.Floor.Doors[0].State.IsLocked, Is.True);
            RunWorlds.Use(world);
            Assert.That(world.Floor.Doors[0].State.IsLocked, Is.False);
        }

        [Test]
        public void PreviewShowsExactlyWhatTheKeyDoes()
        {
            TestWorld world = RunWorlds.Room();
            Npc hostage = RunWorlds.AddNpc(world, "hostage", world.Spot('1'), SpawnRole.Hostage);
            bool isFound = Interactions.InteractionList.TryFind(world.Context, world.Big, out Interactions.InteractionTarget shown);
            Assert.That(isFound, Is.True);
            Assert.That(shown.Id, Is.EqualTo(hostage.Id));
            Assert.That(world.Context.Content.Texts.Contains(shown.TextKey), Is.True);
        }

        [Test]
        public void HintsPointInTheRightDirection()
        {
            Assert.That(StationHints.DirectionOf(new Math.Vec2(0f, -10f)), Is.EqualTo(0));
            Assert.That(StationHints.DirectionOf(new Math.Vec2(10f, 0f)), Is.EqualTo(1));
            Assert.That(StationHints.DirectionOf(new Math.Vec2(0f, 10f)), Is.EqualTo(2));
            Assert.That(StationHints.DirectionOf(new Math.Vec2(-10f, 1f)), Is.EqualTo(3));
            foreach (string key in new[] { "hint_doc", "hint_dealer", "hint_secret", "hint_keycard", "hint_target" })
            {
                Assert.That(TestContent.Db.Texts.All("stations." + key).Count, Is.EqualTo(4), key);
            }
        }

        private static Pickup AddWare(TestWorld world, string item)
        {
            var pickup = new Pickup(world.Floor.NextId(), item) { Pos = world.Spot('2'), PriceCredits = 1 };
            world.Floor.PickupList.Add(pickup);
            return pickup;
        }
    }
}
