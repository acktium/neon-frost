using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>Straßendoc: heilt beide Brüder ganz; sind beide gesund, verkauft er den einen Klon-Chip des Laufs.</summary>
    internal sealed class StationDoc : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (!IsKind(station, StationKind.Doc))
            {
                return Reject(out offer);
            }

            EconomyTuning economy = c.Tuning.Economy;
            if (IsAnyHurt(c.Floor))
            {
                offer = new ServiceOffer("stations.doc_heal", Prices.OfService(c, economy.HealPrice, economy.HealPricePerFloor));
                return true;
            }

            int price = Prices.OfService(c, economy.ChipPrice, economy.ChipPricePerFloor);
            string refusal = RestService.ChipRefusal(c.Run, price) ?? "";
            offer = new ServiceOffer("stations.doc_chip", price, refusal: refusal);
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            station.UseCount++;
            if (!IsAnyHurt(c.Floor))
            {
                c.Run.IsChipBought = true;
                ReviveSystem.ChangeChips(c, 1, "bought");
                return;
            }

            foreach (Player brother in c.Floor.PlayerList)
            {
                HealService.Heal(c, brother, brother.MaxHealth, npc.Id);
            }
        }

        private static bool IsAnyHurt(FloorState floor)
        {
            foreach (Player brother in floor.PlayerList)
            {
                if (brother.IsStanding && brother.Health < brother.MaxHealth)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
