using NeonFrost.Core.Abilities;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>Löscht die nächste Lampe oder schaltet sie wieder ein. Kommt zuletzt: Lampen stehen überall.</summary>
    internal sealed class LampInteraction : Interaction
    {
        public override bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            Prop nearest = null;
            float best = c.Tuning.Lamps.RangePx;
            foreach (Prop prop in c.Floor.PropList)
            {
                float distance = Vec2.Distance(PropInteraction.EdgeOf(prop, player), player.Pos);
                if (distance <= best && !prop.IsDestroyed && Devices.IsLamp(prop) && prop.State.OffLeft <= 0f
                    && PropInteraction.IsInArmsReach(c.Floor, prop, player))
                {
                    nearest = prop;
                    best = distance;
                }
            }

            target = nearest == null ? default : new InteractionTarget(this, nearest.Id, nearest.Pos, nearest.Def.Interaction.HoldSeconds,
                textKey: nearest.State.IsLit ? "stations.lamp_off" : "stations.lamp_on");
            return nearest != null;
        }

        public override void Complete(FloorContext c, Player player, in InteractionTarget target)
        {
            LampService.Toggle(c, player, c.Floor.FindProp(target.Id));
        }
    }
}
