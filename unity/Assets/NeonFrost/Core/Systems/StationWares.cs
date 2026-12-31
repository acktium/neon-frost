using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Legt zu Beginn der Ebene die Ware der Spezialisten aus und schreibt alle Preisschilder. Ändert ein Ereignis oder die
    /// Sonne den Preis, schreibt es sie neu; Anzeige und Kauf lesen danach dasselbe Schild (CreditService.PriceOf).
    /// </summary>
    internal static class StationWares
    {
        // Nummern der Güteklassen.
        private const int TierTwo = 2;
        private const int TierThree = 3;

        /// <summary>Läuft vor jeder Handlung der Aktionstaste.</summary>
        internal static void Step(FloorContext c)
        {
            StationState stations = c.Floor.Stations;
            if (stations.LabelFactor == 0f)
            {
                NoteShopWares(c);
                StockUp(c);
            }

            CloseSoldOut(c);
            float factor = Prices.EventFactor(c);
            if (factor != stations.LabelFactor)
            {
                stations.LabelFactor = factor;
                WriteLabels(c);
            }
        }

        /// <summary>Grundpreis im Laden: Items und Waffen nennen ihn selbst, Munition steht in tuning/economy; 0 heißt: keiner.</summary>
        public static int BasePriceOf(FloorContext c, string item)
        {
            if (c.Content.Items.Contains(item))
            {
                return c.Content.Items[item].ShopPriceCredits;
            }

            if (c.Content.Weapons.Contains(item))
            {
                return c.Content.Weapons[item].ShopPriceCredits;
            }

            return item == PickupKeys.Ammo ? c.Tuning.Economy.ShopAmmoPrice : 0;
        }

        // Die Karte sagt nur, dass etwas Ware ist; ihr Preis zählt nur, wenn es keinen Grundpreis gibt.
        private static void NoteShopWares(FloorContext c)
        {
            foreach (Pickup pickup in c.Floor.PickupList)
            {
                if (pickup.PriceCredits > 0)
                {
                    int basePrice = BasePriceOf(c, pickup.Item);
                    c.Floor.Stations.WareList.Add(
                        new Ware(pickup.Id, 0, basePrice > 0 ? basePrice : pickup.PriceCredits, 0, isShopWare: true));
                }
            }
        }

        /// <summary>Füllt leere Auslagen. FloorBuilder ruft es beim Aufbau; die Preisschilder schreibt der erste Schritt.</summary>
        internal static void StockUp(FloorContext c)
        {
            foreach (Station station in c.Floor.Stations.StationList)
            {
                if (station.OfferList.Count > 0)
                {
                    continue;
                }

                if (station.Level.Kind == StationKind.WeaponDealer)
                {
                    OfferGuns(c, station);
                }
                else if (station.Level.Kind == StationKind.Doc)
                {
                    OfferMods(c, station);
                }
            }
        }

        // Zwei Waffen der Stufe 2; ab einer späteren Ebene liegt auf dem letzten Platz eine der Stufe 3.
        private static void OfferGuns(FloorContext c, Station station)
        {
            EconomyTuning economy = c.Tuning.Economy;
            string last = "";
            for (int i = 0; i < station.Level.OfferSlots.Count; i++)
            {
                bool isTopShelf = i == TierTwo;
                if (isTopShelf && c.Floor.Number < economy.DealerTierThreeFromFloor)
                {
                    continue;
                }

                WeaponDef gun = LootRolls.PickGun(c, c.Loot, isTopShelf ? TierThree : TierTwo, last);
                if (gun != null)
                {
                    last = gun.Id;
                    AddOffer(c, station, new Pickup(c.Floor.NextId(), gun.Id) { Pos = station.Level.OfferSlots[i] },
                        isTopShelf ? economy.TierThreeGunPrice : economy.TierTwoGunPrice,
                        isTopShelf ? economy.TierThreeGunPricePerFloor : economy.TierTwoGunPricePerFloor);
                }
            }
        }

        private static void OfferMods(FloorContext c, Station station)
        {
            EconomyTuning economy = c.Tuning.Economy;
            string last = "";
            foreach (Vec2 slot in station.Level.OfferSlots)
            {
                ModDef mod = LootRolls.PickMod(c, c.Loot, last);
                if (mod != null)
                {
                    last = mod.Id;
                    AddOffer(c, station, new Pickup(c.Floor.NextId(), PickupKeys.Mod) { Pos = slot, Mod = mod.Id },
                        economy.ModPrice, economy.ModPricePerFloor);
                }
            }
        }

        private static void AddOffer(FloorContext c, Station station, Pickup pickup, int price, int perFloor)
        {
            pickup.PrevPos = pickup.Pos;
            c.Floor.PickupList.Add(pickup);
            station.OfferList.Add(pickup.Id);
            c.Floor.Stations.WareList.Add(new Ware(pickup.Id, station.Id, price, perFloor, isShopWare: false));
        }

        // Beim Doc gibt es nur ein Implantat je Ebene: Ist eines weg, räumt er das andere ein.
        private static void CloseSoldOut(FloorContext c)
        {
            foreach (Station station in c.Floor.Stations.StationList)
            {
                if (station.Level.Kind != StationKind.Doc || station.OfferList.Count == 0
                    || CountLying(c, station) == station.OfferList.Count)
                {
                    continue;
                }

                bool isAnyLeft = false;
                for (int i = 0; i < station.OfferList.Count; i++)
                {
                    Pickup left = Find(c.Floor, station.OfferList[i]);
                    if (left != null)
                    {
                        left.Removed = true;
                        isAnyLeft = true;
                    }
                }

                station.OfferList.Clear();
                if (isAnyLeft)
                {
                    c.Notice("notices.doc_closed");
                }
            }
        }

        private static int CountLying(FloorContext c, Station station)
        {
            int lying = 0;
            for (int i = 0; i < station.OfferList.Count; i++)
            {
                lying += Find(c.Floor, station.OfferList[i]) != null ? 1 : 0;
            }

            return lying;
        }

        private static void WriteLabels(FloorContext c)
        {
            foreach (Ware ware in c.Floor.Stations.WareList)
            {
                Pickup pickup = Find(c.Floor, ware.PickupId);
                if (pickup != null)
                {
                    pickup.PriceCredits = ware.IsShopWare
                        ? Prices.OfWare(c, ware.BasePriceCredits)
                        : Prices.OfService(c, ware.BasePriceCredits, ware.PerFloorCredits);
                }
            }
        }

        private static Pickup Find(FloorState floor, int id)
        {
            Pickup pickup = floor.FindPickup(id);
            return pickup == null || pickup.Removed ? null : pickup;
        }
    }
}
