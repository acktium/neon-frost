using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>Heilt sofort; bei vollem Leben bleibt das Item in der Tasche.</summary>
    internal sealed class HealUse : ItemUse
    {
        private readonly float health;

        public HealUse(FieldReader r)
        {
            health = r.Float("health", 1f, 200f, "Lebenspunkte");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return player.Health < player.MaxHealth ? null : RefusalKeys.HealthFull;
        }

        public override void Execute(FloorContext c, Player player)
        {
            HealService.Heal(c, player, health, player.Id);
        }
    }
}
