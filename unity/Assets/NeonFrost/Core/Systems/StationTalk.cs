using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Items;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>Geisel: Einmal ansprechen genügt, den Rest erledigt der Auftrag (FreeCaptives).</summary>
    internal sealed class StationCaptive : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Origin.Role != SpawnRole.Hostage || npc.Brain.IsServed)
            {
                return Reject(out offer);
            }

            offer = new ServiceOffer("stations.free_hostage");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            npc.Brain.IsServed = true;
            Say(c, npc, npc.Enemy.Barks);
        }
    }

    /// <summary>
    /// Informantin in der Bar: markiert einmal den Geheimraum und sagt, wo das Ziel steckt. Danach verkauft sie Schlüsselkarten.
    /// </summary>
    internal sealed class StationInformant : StationService
    {
        private const string Sayings = "barks.informant";

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Origin.Role != SpawnRole.Informant)
            {
                return Reject(out offer);
            }

            EconomyTuning economy = c.Tuning.Economy;
            offer = HasNews(c, npc)
                ? new ServiceOffer("stations.info", Prices.OfService(c, economy.InfoPrice, economy.InfoPricePerFloor))
                : new ServiceOffer("stations.buy_keycard", Prices.OfService(c, economy.KeycardPrice, economy.KeycardPricePerFloor));
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            if (!HasNews(c, npc))
            {
                LoadoutService.AddItem(player.Inventory.ItemList, PickupKeys.Keycard, 1);
                Say(c, npc, Sayings);
                return;
            }

            npc.Brain.IsServed = true;
            SecretRoomService.TryReveal(c);
            if (!StationHints.TryTell(c, npc, HintKind.Target))
            {
                StationHints.TryTell(c, npc, HintKind.Secret);
            }
        }

        private static bool HasNews(FloorContext c, Npc npc)
        {
            return !npc.Brain.IsServed && (SecretRoomService.CanReveal(c.Floor) || StationHints.IsAnyKnown(c, HintKind.Target));
        }
    }

    /// <summary>Obdachloser: teilt gegen eine Spende sein Essen und verrät den Geheimraum, wenn ihn noch keiner kennt.</summary>
    internal sealed class StationHobo : StationService
    {
        private const string Kind = "hobo";

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Kind != Kind || npc.Brain.IsServed)
            {
                return Reject(out offer);
            }

            offer = new ServiceOffer("stations.donate", c.Tuning.Interaction.HoboPriceCredits);
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            npc.Brain.IsServed = true;
            HealService.Heal(c, player, c.Tuning.Interaction.HoboHealth, npc.Id);
            if (!SecretRoomService.TryReveal(c) || !StationHints.TryTell(c, npc, HintKind.Secret))
            {
                Say(c, npc, npc.Enemy.Barks);
            }
        }
    }

    /// <summary>Rudi: kämpft für einen Lebkuchen eine Weile mit und ruht sich danach aus. Zeiten stehen an seinem Verhalten.</summary>
    internal sealed class StationReindeer : StationService
    {
        private const string Kind = "reindeer";
        private const string Food = "cookie";

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            // Ohne programmiertes Verhalten könnte er nicht mitkämpfen; dann nimmt er auch keinen Lebkuchen.
            if (npc.Kind != Kind || npc.IsAlly || c.Blocks.Brain(npc.Kind) == null)
            {
                return Reject(out offer);
            }

            string refusal = npc.Brain.SpecialCooldown > 0f ? "stations.reindeer_tired"
                : player.Inventory.CountOf(Food) == 0 ? "stations.reindeer_hungry" : "";
            offer = new ServiceOffer("stations.feed_reindeer", refusal: refusal);
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            Pockets.TryTake(player, Food);
            float fightSeconds = npc.Enemy.Brain.NumberOr("fightSeconds", 0f);
            npc.AllyLeft = fightSeconds;
            npc.AllyOf = player.Brother;
            npc.Brain.SpecialCooldown = fightSeconds + npc.Enemy.Brain.NumberOr("restSeconds", 0f);
            Say(c, npc, npc.Enemy.Barks);
        }
    }

    /// <summary>Söldnerin: kämpft für den Rest der Ebene an der Seite der Brüder.</summary>
    internal sealed class StationMercenary : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (!IsKind(station, StationKind.Mercenary) || npc.IsAlly || c.Blocks.Brain(npc.Kind) == null)
            {
                return Reject(out offer);
            }

            EconomyTuning economy = c.Tuning.Economy;
            offer = new ServiceOffer("stations.hire", Prices.OfService(c, economy.MercenaryPrice, economy.MercenaryPricePerFloor));
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            station.UseCount++;
            npc.AllyLeft = float.PositiveInfinity;
            npc.AllyOf = player.Brother;
            Say(c, npc, npc.Enemy.Barks);
        }
    }

    /// <summary>Alle übrigen friedlichen Leute mit Sprüchen: Gäste, DJ, Türsteher, Passanten sagen etwas, wenn man sie anspricht.</summary>
    internal sealed class StationSmallTalk : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Faction != Faction.Civil || npc.IsAlly || npc.Enemy.Attack != null || BarksOf(npc).Length == 0)
            {
                return Reject(out offer);
            }

            offer = new ServiceOffer("stations.talk");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            npc.Facing = (player.Pos - npc.Pos).LengthSquared > 0f ? (player.Pos - npc.Pos).Normalized : npc.Facing;
            Say(c, npc, BarksOf(npc));
        }

        private static string BarksOf(Npc npc)
        {
            return npc.Origin.Role == SpawnRole.Guest ? "barks.guest" : npc.Enemy.Barks ?? "";
        }
    }
}
