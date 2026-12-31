using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Der einzige Weg zum gemeinsamen Geldbeutel der Brüder.</summary>
    internal static class CreditService
    {
        /// <param name="player">Wer sie eingesammelt hat, für die Statistik; null bei Belohnungen.</param>
        public static void Earn(FloorContext c, int amount, Player player)
        {
            if (amount <= 0)
            {
                return;
            }

            c.Run.Credits += amount;
            c.Run.Statistics.EarnedCredits += amount;
            if (player != null)
            {
                player.Inventory.CollectedCredits += amount;
            }

            Report(c, player, amount);
        }

        /// <summary>Bezahlt; falsch und ohne Wirkung, wenn es nicht reicht.</summary>
        public static bool TrySpend(FloorContext c, int amount, Player player)
        {
            if (amount > c.Run.Credits)
            {
                return false;
            }

            c.Run.Credits -= amount;
            c.Run.Statistics.SpentCredits += amount;
            Report(c, player, -amount);
            return true;
        }

        /// <summary>
        /// Was ein Fund jetzt kostet: genau sein Preisschild. StationWares schreibt es neu, wenn sich ein Preis ändert (Run/Prices).
        /// Reine Lesefunktion, auch für Preview.
        /// </summary>
        public static int PriceOf(FloorState floor, Pickup pickup)
        {
            return pickup.PriceCredits;
        }

        private static void Report(FloorContext c, Player player, int change)
        {
            c.Emit(new SimEvent(SimEventKind.CreditsChanged, player == null ? 0 : player.Id, amount: change, amount2: c.Run.Credits));
        }
    }
}
