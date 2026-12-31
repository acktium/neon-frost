using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>Betrunkener Weihnachtsmann: Wer ihm aufhilft, bekommt sicher eine Kleinigkeit und ein paar Credits.</summary>
    internal sealed class StationSanta : StationService
    {
        // So liegt beides nebeneinander vor ihm.
        private const float GiftSidePx = 22f;
        private const float GiftBelowPx = 26f;

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Kind != c.Tuning.City.Santa.Kind || npc.Brain.IsServed)
            {
                return Reject(out offer);
            }

            offer = new ServiceOffer("stations.help_santa");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            CitySanta tuning = c.Tuning.City.Santa;
            npc.Brain.IsServed = true;

            // Zugesagt ist zugesagt: Diese Heilung dünnt niemand aus.
            LootService.Drop(c, c.Loot.Pick(tuning.Items), npc.Pos + new Vec2(-GiftSidePx, GiftBelowPx));
            LootService.Drop(c, PickupKeys.Credits, npc.Pos + new Vec2(GiftSidePx, GiftBelowPx),
                tuning.Credits + tuning.CreditsPerFloor * c.Floor.Number);
            Say(c, npc, "barks.santa_thanks");
            c.Emit(new SimEvent(SimEventKind.Sound, npc.Id, pos: npc.Pos, amount: 1f, key: "jingle"));
        }
    }

    /// <summary>Sternsinger: Solange sie singen, heilt jede Spende alle, die stehen.</summary>
    internal sealed class StationSinger : StationService
    {
        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            if (npc.Origin.Role != SpawnRole.Singer || c.Floor.Stations.Incident.Kind != IncidentKind.Carol)
            {
                return Reject(out offer);
            }

            offer = new ServiceOffer(c.TextOfSeason("stations.donate_singers"), c.Tuning.City.Carol.PriceCredits,
                refusal: StationHobo.IsAnyHurt(c) ? "" : "stations.donate_healthy");
            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            foreach (Player brother in c.Floor.PlayerList)
            {
                HealService.Heal(c, brother, c.Tuning.City.Carol.Health, npc.Id);
            }

            Say(c, npc, Brains.Chatter.Singer);
        }
    }
}
