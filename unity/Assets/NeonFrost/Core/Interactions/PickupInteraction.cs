using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>Hebt den nächsten Fund auf oder kauft Ware. Lose Credits und Munition zählen nicht: Sie kommen von selbst.</summary>
    internal sealed class PickupInteraction : Interaction
    {
        public override bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            Pickup best = null;
            float bestDistance = c.Tuning.Interaction.PickupRangePx;
            foreach (Pickup pickup in c.Floor.PickupList)
            {
                float distance = Vec2.Distance(pickup.Pos, player.Pos);
                if (!pickup.Removed && distance <= bestDistance && !PickupService.IsLoose(pickup))
                {
                    best = pickup;
                    bestDistance = distance;
                }
            }

            target = default;
            if (best == null)
            {
                return false;
            }

            target = new InteractionTarget(this, best.Id, best.Pos, 0f, CreditService.PriceOf(c.Floor, best),
                refusal: PickupService.Refusal(c, player, best) ?? "");
            return true;
        }

        public override void Complete(FloorContext c, Player player, in InteractionTarget target)
        {
            if (target.Refusal.Length > 0)
            {
                c.Emit(new SimEvent(SimEventKind.Refused, player.Id, target.Id, player.Pos, key: target.Refusal));
                return;
            }

            PickupService.TryTake(c, player, c.Floor.FindPickup(target.Id));
        }
    }
}
