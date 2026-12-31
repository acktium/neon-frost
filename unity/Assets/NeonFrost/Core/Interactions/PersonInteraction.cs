using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>
    /// Spricht die nächste Figur an, die etwas anbietet: Händler, Wirt, Doc, Geisel, Gast. Was sie anbietet, steht in den
    /// Diensten (StationServiceList); hier wird nur gesucht, bezahlt und abgelehnt.
    /// </summary>
    internal sealed class PersonInteraction : Interaction
    {
        public override bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            return TryFind(c, player, isObjective: false, out target);
        }

        /// <summary>Die nächste Figur, die ein offener Auftrag meint, auch wenn jemand anderes näher steht.</summary>
        public bool TryFindObjective(FloorContext c, Player player, out InteractionTarget target)
        {
            return TryFind(c, player, isObjective: true, out target);
        }

        private bool TryFind(FloorContext c, Player player, bool isObjective, out InteractionTarget target)
        {
            float nearest = c.Tuning.Interaction.PersonRangePx;
            target = default;
            bool isFound = false;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, player.Pos);
                if (distance > nearest || !npc.IsStanding || npc.Status.IsDisabled || npc.IsBoss
                    || isObjective && !ObjectiveTargets.IsOpen(c.Floor, npc.Id)
                    || FactionRules.IsHostileToBrothers(c, npc) && c.Run.Wanted.Stars == 0
                    || !TryOffer(c, player, npc, out StationService _, out ServiceOffer offer))
                {
                    continue;
                }

                // Ist zu wenig Geld da, steht das schon an der Beschriftung und nicht erst nach dem Druck.
                string refusal = offer.Refusal.Length == 0 && offer.PriceCredits > c.Run.Credits ? "stations.no_credits" : offer.Refusal;
                target = new InteractionTarget(this, npc.Id, npc.Pos, offer.Seconds, offer.PriceCredits, offer.TextKey, refusal,
                    offer.Count, offer.Reward);
                nearest = distance;
                isFound = true;
            }

            return isFound;
        }

        public override void Complete(FloorContext c, Player player, in InteractionTarget target)
        {
            Npc npc = c.Floor.FindNpc(target.Id);
            if (target.Refusal.Length > 0)
            {
                c.Emit(new SimEvent(SimEventKind.Refused, player.Id, npc.Id, player.Pos, key: target.Refusal));
                return;
            }

            if (TryOffer(c, player, npc, out StationService service, out ServiceOffer offer)
                && (offer.PriceCredits <= 0 || CreditService.TrySpend(c, offer.PriceCredits, player)))
            {
                service.Perform(c, player, npc, StationOf(c.Floor, npc));
            }
        }

        private static bool TryOffer(FloorContext c, Player player, Npc npc, out StationService service, out ServiceOffer offer)
        {
            Station station = StationOf(c.Floor, npc);
            IReadOnlyList<StationService> services = StationServiceList.All;
            for (int i = 0; i < services.Count; i++)
            {
                service = services[i];
                if (service.TryOffer(c, player, npc, station, out offer))
                {
                    return true;
                }
            }

            service = null;
            offer = default;
            return false;
        }

        private static Station StationOf(FloorState floor, Npc npc)
        {
            foreach (Station station in floor.Stations.StationList)
            {
                if (station.NpcId == npc.Id)
                {
                    return station;
                }
            }

            return null;
        }
    }
}
