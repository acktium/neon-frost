using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>Barkeeper: Glühwein für diesen Bruder und beim ersten Glas ein Hinweis, der auf dieser Ebene stimmt.</summary>
    internal sealed class StationBar : StationService
    {
        private const string MulledWine = "gluehwein";

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (!IsKind(station, StationKind.Bar) || npc.Id != station.NpcId)
            {
                return Reject(out offer);
            }

            EconomyTuning economy = c.Tuning.Economy;
            bool isSated = player.Inventory.WineLeft > 0f && player.Health >= player.MaxHealth;
            offer = new ServiceOffer(c.TextOfSeason("stations.wine"), Prices.OfService(c, economy.WinePrice, economy.WinePricePerFloor),
                refusal: isSated ? "stations.wine_enough" : "");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            EconomyTuning economy = c.Tuning.Economy;
            HealService.Heal(c, player, economy.BarWineHealth, npc.Id);

            // Frischt auf und stapelt nicht. Das Wackeln beim Zielen kommt vom selben Getränk wie aus dem Automaten.
            InventoryState inventory = player.Inventory;
            inventory.WineLeft = System.MathF.Max(inventory.WineLeft, economy.BarWineSeconds);
            inventory.WineDamageFactor = economy.BarWineDamageFactor;
            inventory.WineSwayRadians = c.Content.Items.Contains(MulledWine)
                ? c.Content.Items[MulledWine].Use.NumberOr("aimSwayDegrees", 0f) * MathUtil.DegreesToRadians
                : 0f;
            if (station.UseCount++ == 0)
            {
                StationHints.TryTell(c, npc, HintKind.Service);
            }
        }
    }
}
