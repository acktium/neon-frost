using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Panzerhaut: mehr Leben, und der Körper zählt als Panzerung.</summary>
    internal sealed class ArmorSkin : Passive
    {
        private readonly float healthFactor;

        public ArmorSkin(FieldReader r)
        {
            healthFactor = r.Float("healthFactor", 1f, 5f, "Lebensfaktor");
        }

        public override void Install(FloorContext c, Actor owner, PassiveSlot slot, bool isNew)
        {
            HealService.Initialize(owner, owner.Health * healthFactor, owner.MaxHealth * healthFactor, owner.Shield, owner.MaxShield);
            owner.Body = BodyKind.Armor;
        }
    }
}
