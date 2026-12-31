using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>Hilft dem liegenden Bruder auf.</summary>
    internal sealed class ReviveInteraction : Interaction
    {
        public override bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            ReviveTuning tuning = c.Tuning.Revive;
            foreach (Player other in c.Floor.PlayerList)
            {
                if (other.IsDowned && other.Id != player.Id && Vec2.Distance(other.Pos, player.Pos) <= tuning.ReviveRangePx)
                {
                    float seconds = PlayerStats.Of(c, player, Stat.ReviveTime,
                        tuning.ReviveSeconds * c.Run.Options.ReviveSecondsFactor);
                    target = new InteractionTarget(this, other.Id, other.Pos, seconds, textKey: "stations.revive");
                    return true;
                }
            }

            target = default;
            return false;
        }

        public override void Hold(FloorContext c, Player player, in InteractionTarget target)
        {
            ((Player)c.Floor.FindActor(target.Id)).Revive.HelperId = player.Id;
        }

        public override void Complete(FloorContext c, Player player, in InteractionTarget target)
        {
            ReviveTuning tuning = c.Tuning.Revive;
            var other = (Player)c.Floor.FindActor(target.Id);
            float health = tuning.ReviveHealthFraction * c.Run.Options.ReviveHealthFactor;
            HealService.Revive(c, other, health, tuning.ReviveInvulnerableSeconds, player.Id, "revive");
            c.Run.Statistics.Revives++;
        }
    }
}
