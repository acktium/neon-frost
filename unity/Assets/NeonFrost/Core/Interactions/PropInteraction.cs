using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Interactions
{
    /// <summary>
    /// Benutzt das nächste Ding, das jetzt etwas hergibt. Wie jede Art wirkt, steht in StationDevices; Auftragsziele melden
    /// sich über Prop.State.IsUsed, nicht über einen Aufruf.
    /// </summary>
    internal sealed class PropInteraction : Interaction
    {
        // Der Rand eines Dings an der Wand liegt genau auf der Kachelgrenze; so weit davor beginnt die Hand.
        private const float EdgeInsetPx = 1f;

        public override bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            return TryFind(c, player, c.Tuning.Interaction.PropRangePx, isObjective: false, out target);
        }

        /// <summary>Das nächste Ding, das ein offener Auftrag verlangt; es darf etwas weiter weg sein als alles andere.</summary>
        public bool TryFindObjective(FloorContext c, Player player, out InteractionTarget target)
        {
            return TryFind(c, player, c.Tuning.Interaction.ObjectiveRangePx, isObjective: true, out target);
        }

        private bool TryFind(FloorContext c, Player player, float range, bool isObjective, out InteractionTarget target)
        {
            float nearest = range;
            target = default;
            bool isFound = false;
            foreach (Prop prop in c.Floor.PropList)
            {
                if (prop.Def.Interaction == null || prop.IsDestroyed
                    || prop.State.IsUsed && !StationBlessing.IsOffered(c, prop))
                {
                    continue;
                }

                float distance = Vec2.Distance(EdgeOf(prop, player), player.Pos);
                if (distance > nearest || isObjective && !ObjectiveTargets.IsOpen(c.Floor, prop.Id)
                    || !IsInArmsReach(c.Floor, prop, player)
                    || !StationDevices.TryOffer(c, player, prop, out ServiceOffer offer))
                {
                    continue;
                }

                string refusal = offer.Refusal.Length == 0 && offer.PriceCredits > c.Run.Credits ? "stations.no_credits" : offer.Refusal;
                target = new InteractionTarget(this, prop.Id, prop.Pos, offer.Seconds, offer.PriceCredits, offer.TextKey, refusal,
                    offer.Count, offer.Reward);
                nearest = distance;
                isFound = true;
            }

            return isFound;
        }

        /// <summary>Die Stelle des Dings, die dem Bruder am nächsten ist.</summary>
        internal static Vec2 EdgeOf(Prop prop, Player player)
        {
            return prop.Def.Body == null ? prop.Pos : prop.Body.ClosestPoint(player.Pos);
        }

        /// <summary>Kommt er mit der Hand heran, ohne Wand, Fenster oder geschlossene Tür dazwischen?</summary>
        internal static bool IsInArmsReach(FloorState floor, Prop prop, Player player)
        {
            Vec2 edge = EdgeOf(prop, player);
            Vec2 way = player.Pos - edge;
            return way.Length <= EdgeInsetPx || LineOfSight.IsInArmsReach(floor, player.Pos, edge + way.Normalized * EdgeInsetPx);
        }

        public override void Hold(FloorContext c, Player player, in InteractionTarget target)
        {
            StationDevices.Hold(c, player, c.Floor.FindProp(target.Id));
        }

        public override void Complete(FloorContext c, Player player, in InteractionTarget target)
        {
            if (target.Refusal.Length > 0)
            {
                c.Emit(new Api.SimEvent(Api.SimEventKind.Refused, player.Id, target.Id, player.Pos, key: target.Refusal));
                return;
            }

            StationDevices.Use(c, player, c.Floor.FindProp(target.Id), target.PriceCredits);
        }
    }
}
