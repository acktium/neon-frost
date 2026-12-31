using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Glücksautomat: fester Einsatz, offene Quoten, wenige Spiele je Ebene. Im Mittel verliert man ein wenig; die Quoten stehen
    /// an der Beschriftung und sind genau die, mit denen hier gewürfelt wird.
    /// </summary>
    internal static class StationSlot
    {
        public static ServiceOffer Offer(FloorContext c)
        {
            return new ServiceOffer("stations.slot", c.Tuning.City.Slot.PriceCredits);
        }

        /// <summary>Ein Spiel; der Einsatz ist schon bezahlt.</summary>
        public static void Play(FloorContext c, Player player, Prop prop)
        {
            CitySlot tuning = c.Tuning.City.Slot;
            int factor = FactorOf(tuning, c.World.NextFloat(), out string notice);
            CreditService.Earn(c, tuning.PriceCredits * factor, player);
            c.Notice(notice, importance: factor >= tuning.JackpotFactor ? 2 : 1);
            if (prop.State.UseCount >= tuning.Plays)
            {
                prop.State.IsUsed = true;
                c.Notice("run.slot_empty");
            }
        }

        /// <summary>Was ein Wurf zwischen 0 und 1 auszahlt, als Vielfaches des Einsatzes; der seltenste Gewinn liegt ganz unten.</summary>
        public static int FactorOf(CitySlot tuning, float roll, out string notice)
        {
            float limit = tuning.JackpotChance;
            if (roll < limit)
            {
                notice = "run.slot_jackpot";
                return tuning.JackpotFactor;
            }

            limit += tuning.QuadChance;
            if (roll < limit)
            {
                notice = "run.slot_quad";
                return tuning.QuadFactor;
            }

            limit += tuning.DoubleChance;
            if (roll < limit)
            {
                notice = "run.slot_double";
                return tuning.DoubleFactor;
            }

            bool isBack = roll < limit + tuning.BackChance;
            notice = isBack ? "run.slot_back" : "run.slot_nothing";
            return isBack ? 1 : 0;
        }
    }
}
