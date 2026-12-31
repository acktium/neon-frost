using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>
    /// Heilt den Bruder, dessen Schlag das Ziel getötet hat. Der Mindestabstand steht am Bruder (WeaponState.KillHealLeft) und
    /// gilt für jede Heilung durch Töten gemeinsam.
    /// </summary>
    internal sealed class Lifesteal : HitEffect
    {
        private readonly float healthPerKill;
        private readonly float cooldownSeconds;

        public Lifesteal(FieldReader r)
        {
            healthPerKill = r.Float("healthPerKill", 1f, 50f, "Lebenspunkte je Tötung");
            cooldownSeconds = r.Float("cooldownSeconds", 0f, 20f, "Mindestabstand zwischen zwei Heilungen");
        }

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            if (input.Killed && c.Floor.FindActor(input.SourceId) is Player player)
            {
                KillHealService.Add(player, healthPerKill, cooldownSeconds);
            }
        }
    }
}
