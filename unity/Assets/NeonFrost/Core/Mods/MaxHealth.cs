using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Erhöht das höchste Leben; beim Einbau heilt es zusätzlich.</summary>
    internal sealed class MaxHealth : Passive
    {
        private readonly float amount;
        private readonly float healNow;

        public MaxHealth(FieldReader r)
        {
            amount = r.Float("amount", 1f, 200f, "zusätzliches höchstes Leben");
            healNow = r.Float("healNow", 0f, 200f, "sofort geheilte Lebenspunkte");
        }

        public override void Install(FloorContext c, Actor owner, PassiveSlot slot, bool isNew)
        {
            HealService.SetMaxHealth(owner, owner.MaxHealth + amount);
            if (isNew)
            {
                HealService.Heal(c, owner, healNow, owner.Id);
            }
        }
    }
}
