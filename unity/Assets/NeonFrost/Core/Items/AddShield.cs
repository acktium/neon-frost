using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>Schildzelle: gibt Schild bis zu einer Grenze.</summary>
    internal sealed class AddShield : ItemUse
    {
        private readonly float shield;
        private readonly float maxShield;

        public AddShield(FieldReader r)
        {
            shield = r.Float("shield", 1f, 200f, "Schildpunkte");
            maxShield = r.Float("maxShield", 1f, 200f, "höchster Schild durch dieses Item");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return player.Shield < maxShield ? null : RefusalKeys.ShieldFull;
        }

        public override void Execute(FloorContext c, Player player)
        {
            HealService.AddShield(c, player, shield, maxShield, player.Id);
        }
    }
}
