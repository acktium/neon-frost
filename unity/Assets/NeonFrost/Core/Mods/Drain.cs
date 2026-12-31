using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Heilt den Träger um einen Teil des Lebens, das sein Treffer wirklich nahm; Schild zählt nicht.</summary>
    internal sealed class Drain : Passive
    {
        private readonly float damageFraction;

        public Drain(FieldReader r)
        {
            damageFraction = r.Float("damageFraction", 0.05f, 1f, "geheilter Anteil des Schadens");
        }

        public override void AfterHitDealt(FloorContext c, Actor owner, PassiveSlot slot, Actor target, in HitRequest request,
            in HitResult result)
        {
            HealService.Heal(c, owner, result.HealthLost * damageFraction, owner.Id);
        }
    }
}
