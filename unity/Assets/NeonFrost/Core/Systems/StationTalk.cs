using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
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
                ? new ServiceOffer(StationHints.OfferKey(c), Prices.OfService(c, economy.InfoPrice, economy.InfoPricePerFloor))
                : new ServiceOffer("stations.buy_keycard", Prices.OfService(c, economy.KeycardPrice, economy.KeycardPricePerFloor));
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            if (!HasNews(c, npc))
            {
                EconomyTuning economy = c.Tuning.Economy;
                LoadoutService.AddItem(player.Inventory.ItemList, PickupKeys.Keycard, 1);
                c.Emit(new SimEvent(SimEventKind.PickedUp, player.Id, pos: player.Pos, amount: 1f,
                    amount2: Prices.OfService(c, economy.KeycardPrice, economy.KeycardPricePerFloor), key: PickupKeys.Keycard));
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

    /// <summary>
    /// Obdachloser: teilt gegen einen Lebkuchen oder eine Spende sein Essen und verrät den Geheimraum, wenn ihn noch keiner
    /// kennt. Bringt beides nichts, nimmt er auch nichts.
    /// </summary>
    internal sealed class StationHobo : StationService
    {
        private const string Kind = "hobo";
        private const string Gift = "cookie";

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Kind != Kind || npc.Brain.IsServed)
            {
                return Reject(out offer);
            }

            string refusal = IsAnyHurt(c) || SecretRoomService.CanReveal(c.Floor) ? "" : "stations.donate_useless";
            offer = player.Inventory.CountOf(Gift) > 0
                ? new ServiceOffer("stations.donate_cookie", refusal: refusal)
                : new ServiceOffer("stations.donate", c.Tuning.Interaction.HoboPriceCredits, refusal: refusal);
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            // Wer einen Lebkuchen hat, bekam ihn als Preis angeboten und hat keine Credits bezahlt.
            Pockets.TryTake(player, Gift);
            npc.Brain.IsServed = true;
            foreach (Player brother in c.Floor.PlayerList)
            {
                HealService.Heal(c, brother, c.Tuning.Interaction.HoboHealth, npc.Id);
            }

            if (!SecretRoomService.TryReveal(c) || !StationHints.TryTell(c, npc, HintKind.Secret))
            {
                Say(c, npc, npc.Enemy.Barks);
            }
        }

        /// <summary>Steht ein Bruder, dem Leben fehlt?</summary>
        internal static bool IsAnyHurt(FloorContext c)
        {
            foreach (Player brother in c.Floor.PlayerList)
            {
                if (brother.IsStanding && brother.Health < brother.MaxHealth)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Rudi: kommt für einen Lebkuchen bis zum Ende der Ebene mit; Kampf und Ruhe wechseln sich ab (PetBrain). Ohne Lebkuchen
    /// lässt er sich nur streicheln.
    /// </summary>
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

            offer = new ServiceOffer(player.Inventory.CountOf(Food) > 0 ? "stations.feed_reindeer" : "stations.pet_reindeer");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            Say(c, npc, npc.Enemy.Barks);
            if (!Pockets.TryTake(player, Food))
            {
                return;
            }

            npc.AllyLeft = float.PositiveInfinity;
            npc.AllyOf = player.Brother;
            c.Emit(new SimEvent(SimEventKind.Sound, npc.Id, pos: npc.Pos, amount: 1f, key: "jingle"));
            c.Notice("notices.reindeer_joined", importance: 2);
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
            float health = npc.MaxHealth + c.Tuning.City.MercenaryHealthPerFloor * c.Floor.Number;
            HealService.Initialize(npc, health, health, npc.Shield, npc.MaxShield);
            Say(c, npc, "barks.merc_hired");
            c.Notice("notices.mercenary_joined", importance: 2);
        }
    }

    /// <summary>
    /// Alle übrigen friedlichen Leute mit Sprüchen: Gäste, DJ, Türsteher, Passanten sagen etwas, wenn man sie anspricht, und zwar
    /// dasselbe wie von selbst (Chatter): nach dem Einschalten des Stroms also etwas Hoffnungsvolles.
    /// </summary>
    internal sealed class StationSmallTalk : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Faction != Faction.Civil || npc.IsAlly || npc.Brain.Mood == NpcMood.Combat || !HasWords(npc))
            {
                return Reject(out offer);
            }

            offer = new ServiceOffer("stations.talk");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            npc.Facing = (player.Pos - npc.Pos).LengthSquared > 0f ? (player.Pos - npc.Pos).Normalized : npc.Facing;
            Say(c, npc, Chatter.GroupOf(c, npc));
        }

        private static bool HasWords(Npc npc)
        {
            return npc.Origin.Role == SpawnRole.Guest || !string.IsNullOrEmpty(npc.Enemy.Barks);
        }
    }
}
