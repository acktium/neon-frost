using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>
    /// Steigt in das nächste Versteck ein und wieder aus. Wer drin ist, hat kein anderes Ziel. Ein brennender Bruder bekommt
    /// keines angeboten, er flöge sofort wieder heraus.
    /// </summary>
    internal sealed class HideoutInteraction : Interaction
    {
        private readonly bool needsSneaking;

        /// <param name="needsSneaking">Wahr: gilt nur für Schleichende; so hat Verstecken dann Vorrang vor Funden und Türen.</param>
        public HideoutInteraction(bool needsSneaking)
        {
            this.needsSneaking = needsSneaking;
        }

        public override bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            target = default;
            if (player.IsHidden)
            {
                Prop own = c.Floor.FindProp(player.Hideout.PropId);
                target = new InteractionTarget(this, own.Id, own.Pos, own.Def.Interaction.ExitHoldSeconds,
                    textKey: "stations.hideout_leave");
                return true;
            }

            if (needsSneaking && !player.Motion.IsSneaking || player.Status.Has(StatusKind.Burning))
            {
                return false;
            }

            Prop nearest = null;
            float best = c.Tuning.Hideout.RangePx;
            foreach (Prop prop in c.Floor.PropList)
            {
                float distance = Vec2.Distance(PropInteraction.EdgeOf(prop, player), player.Pos);
                if (distance <= best && !prop.IsDestroyed && HideoutService.IsHideout(prop)
                    && PropInteraction.IsInArmsReach(c.Floor, prop, player))
                {
                    nearest = prop;
                    best = distance;
                }
            }

            if (nearest == null)
            {
                return false;
            }

            bool isTaken = HideoutService.OccupantOf(c.Floor, nearest) != null;
            target = new InteractionTarget(this, nearest.Id, nearest.Pos, isTaken ? 0f : nearest.Def.Interaction.HoldSeconds,
                textKey: "stations.hideout_enter", refusal: isTaken ? "stations.hideout_taken" : "");
            return true;
        }

        public override void Complete(FloorContext c, Player player, in InteractionTarget target)
        {
            if (target.Refusal.Length > 0)
            {
                c.Emit(new SimEvent(SimEventKind.Refused, player.Id, target.Id, player.Pos, key: target.Refusal));
            }
            else if (player.IsHidden)
            {
                HideoutService.Leave(c, player);
            }
            else
            {
                HideoutService.Enter(c, player, c.Floor.FindProp(target.Id));
            }
        }
    }
}
