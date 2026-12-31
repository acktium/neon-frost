using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>Waffenhändler: gibt so viel Munition wie ein Fund. Seine Waffen liegen als Ware aus (StationWares).</summary>
    internal sealed class StationAmmo : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (!IsKind(station, StationKind.WeaponDealer))
            {
                return Reject(out offer);
            }

            EconomyTuning economy = c.Tuning.Economy;
            offer = new ServiceOffer("stations.ammo", Prices.OfService(c, economy.AmmoPrice, economy.AmmoPricePerFloor),
                refusal: PickupService.AmmoGain(c, player, false) > 0 ? "" : "stations.ammo_full");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            station.UseCount++;
            PickupService.AmmoGain(c, player, true);
        }
    }

    /// <summary>Panzerschmiedin: gibt diesem Bruder Schild durch Platten, bis zu einer Obergrenze.</summary>
    internal sealed class StationArmorer : StationService
    {
        // Weniger als so viel Zuwachs wäre den Preis nicht wert; dann verkauft sie nichts.
        private const float SmallestGain = 5f;

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (!IsKind(station, StationKind.Armorer))
            {
                return Reject(out offer);
            }

            EconomyTuning economy = c.Tuning.Economy;
            bool isFull = player.Shield >= economy.PlatesMaxShield - SmallestGain;
            offer = new ServiceOffer("stations.plates", Prices.OfService(c, economy.PlatesPrice, economy.PlatesPricePerFloor),
                refusal: isFull ? "stations.plates_full" : "");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            station.UseCount++;
            HealService.AddShield(c, player, c.Tuning.Economy.PlatesShield, c.Tuning.Economy.PlatesMaxShield, npc.Id);
        }
    }

    /// <summary>
    /// Ladenbesitzerin: kauft die Waffe in der Hand für einen Teil ihres Ladenpreises. Gehalten statt gedrückt, damit niemand
    /// aus Versehen seine Waffe hergibt; die letzte Schusswaffe nimmt sie nie.
    /// </summary>
    internal sealed class StationShop : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (!IsKind(station, StationKind.Shop) || player.Weapons.GunList.Count < WeaponState.MaxGuns || OfferFor(c, player) <= 0)
            {
                return Reject(out offer);
            }

            // Ein negativer Preis ist Geld für die Brüder; so zeigt ihn auch die Beschriftung.
            offer = new ServiceOffer("stations.sell_gun", -OfferFor(c, player), c.Tuning.Economy.SellHoldSeconds);
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            int credits = OfferFor(c, player);
            WeaponState weapons = player.Weapons;
            weapons.GunList.RemoveAt(weapons.ActiveGun);
            weapons.ActiveGun = 0;
            weapons.Charge = 0f;
            weapons.Heat = 0f;
            weapons.HeatLock = 0f;
            station.UseCount++;
            CreditService.Earn(c, credits, player);
            c.Emit(new Api.SimEvent(Api.SimEventKind.WeaponSwitched, player.Id, pos: player.Pos, key: weapons.Active.Def.Id));
        }

        private static int OfferFor(FloorContext c, Player player)
        {
            WeaponDef gun = player.Weapons.Active.Def;
            int basePrice = StationWares.BasePriceOf(c, gun.Id);
            if (basePrice == 0 && gun.Tier >= 2)
            {
                // Was kein Laden führt, schätzt sie wie der Waffenhändler; die billigste und teuerste Ware begrenzen auch das.
                basePrice = gun.Tier == 2 ? c.Tuning.Economy.TierTwoGunPrice : c.Tuning.Economy.TierThreeGunPrice;
            }

            return basePrice > 0 ? (int)(Prices.OfWare(c, basePrice) * c.Tuning.Economy.SellFraction) : 0;
        }
    }
}
