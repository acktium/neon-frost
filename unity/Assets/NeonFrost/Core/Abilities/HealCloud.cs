using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Nanowolke: heilt beide Brüder im Kreis, löscht Brand und stellt einen liegenden Bruder auf.</summary>
    internal sealed class HealCloud : Ability
    {
        private const string ReviveWay = "cloud";

        private readonly float radiusPx;
        private readonly float health;
        private readonly float reviveHealthFraction;

        public HealCloud(FieldReader r)
        {
            radiusPx = r.Float("radiusPx", 50f, 600f, "Radius");
            health = r.Float("health", 1f, 200f, "Lebenspunkte je Bruder");
            reviveHealthFraction = r.Float("reviveHealthFraction", 0.05f, 1f, "Lebensanteil eines aufgestellten Bruders");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            foreach (Player brother in floor.PlayerList)
            {
                if (Helps(player, brother))
                {
                    return null;
                }
            }

            return RefusalKeys.NobodyToHeal;
        }

        public override void Execute(FloorContext c, Player player)
        {
            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, pos: player.Pos, amount: radiusPx, key: player.Class.Id));
            foreach (Player brother in c.Floor.PlayerList)
            {
                if (!Helps(player, brother))
                {
                    continue;
                }

                if (brother.IsDowned)
                {
                    HealService.Revive(c, brother, reviveHealthFraction, c.Tuning.Revive.ReviveInvulnerableSeconds, player.Id,
                        ReviveWay);
                    continue;
                }

                HealService.Heal(c, brother, health, player.Id);
                StatusService.End(c, brother, StatusKind.Burning);
            }
        }

        private bool Helps(Player player, Player brother)
        {
            return Vec2.Distance(player.Pos, brother.Pos) <= radiusPx
                && (brother.IsDowned || brother.Health < brother.MaxHealth || brother.Status.Has(StatusKind.Burning));
        }
    }
}
