using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Spendenbox am Weihnachtsbaum: Ist er beschenkt, kaufen die Brüder dort einmal je Ebene den Weihnachtssegen. Der erste
    /// Gefallene steht dann einmal von selbst wieder auf. Vor einem Boss gibt es ihn nicht.
    /// </summary>
    internal static class StationBlessing
    {
        /// <summary>Gibt dieses Ding jetzt noch den Segen her, obwohl seine Geschenke schon weg sind?</summary>
        public static bool IsOffered(FloorContext c, Prop prop)
        {
            return prop.Def.Interaction != null && prop.Def.Interaction.Kind == PropInteractionKind.ChristmasTree && prop.State.IsUsed
                && !c.Floor.City.IsBlessingBought && string.IsNullOrEmpty(c.Floor.Def.Boss);
        }

        public static ServiceOffer Offer(FloorContext c)
        {
            CityBlessing tuning = c.Tuning.City.Blessing;
            return new ServiceOffer("stations.bless", Prices.OfService(c, tuning.PriceCredits, tuning.PricePerFloor), tuning.HoldSeconds);
        }

        /// <summary>Bezahlt ist schon.</summary>
        public static void Bless(FloorContext c)
        {
            c.Floor.City.IsBlessingBought = true;
            c.Notice("notices.blessed", importance: 2);
        }

        /// <summary>Hebt den ersten Gefallenen auf; läuft vor allem, was sonst bei Gefallenen geschieht.</summary>
        public static void Step(FloorContext c)
        {
            CityState city = c.Floor.City;
            if (!city.IsBlessingBought || city.IsBlessingUsed)
            {
                return;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsDowned)
                {
                    CityBlessing tuning = c.Tuning.City.Blessing;
                    city.IsBlessingUsed = true;
                    HealService.Revive(c, player, tuning.HealthFraction, tuning.InvulnerableSeconds, 0, "blessing");
                    c.Notice("notices.blessing_used", importance: 2);
                    return;
                }
            }
        }
    }
}
