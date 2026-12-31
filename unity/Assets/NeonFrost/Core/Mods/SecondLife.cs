using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Fängt einmal je Ebene den Niedergang ab. Je Ebene entsteht der Platz neu, damit ist es wieder frei.</summary>
    internal sealed class SecondLife : Passive
    {
        private const string ReviveWay = "second";

        private readonly float healthFraction;
        private readonly float invulnerableSeconds;

        public SecondLife(FieldReader r)
        {
            healthFraction = r.Float("healthFraction", 0.05f, 1f, "Lebensanteil danach");
            invulnerableSeconds = r.Float("invulnerableSeconds", 0f, 10f, "Unverwundbarkeit danach");
        }

        public override bool TrySave(FloorContext c, Actor owner, PassiveSlot slot)
        {
            if (slot.Counter > 0 || !(owner is Player player))
            {
                return false;
            }

            slot.Counter = 1;
            HealService.Revive(c, player, healthFraction, invulnerableSeconds, 0, ReviveWay);
            return true;
        }
    }
}
