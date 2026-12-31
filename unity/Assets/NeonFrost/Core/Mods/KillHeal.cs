using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Heilt nach einer Tötung im Nahkampf, höchstens einmal je Abstand. Die Pause teilt er mit Waffen, die durch Töten heilen.
    /// </summary>
    internal sealed class KillHeal : Passive
    {
        private readonly float health;
        private readonly float cooldownSeconds;

        public KillHeal(FieldReader r)
        {
            health = r.Float("health", 1f, 50f, "Lebenspunkte");
            cooldownSeconds = r.Float("cooldownSeconds", 0f, 20f, "Mindestabstand zwischen zwei Heilungen");
        }

        public override void AfterHitDealt(FloorContext c, Actor owner, PassiveSlot slot, Actor target, in HitRequest request,
            in HitResult result)
        {
            if (owner is Player player && result.IsLethal && (request.Flags & HitFlags.Melee) != 0)
            {
                KillHealService.Add(player, health, cooldownSeconds);
            }
        }
    }
}
