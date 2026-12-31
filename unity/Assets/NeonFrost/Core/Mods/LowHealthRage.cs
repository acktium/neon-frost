using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Macht stark und schnell, solange das Leben niedrig ist.</summary>
    internal sealed class LowHealthRage : Passive
    {
        private readonly float belowHealthFraction;
        private readonly float damageFactor;
        private readonly float speedFactor;

        public LowHealthRage(FieldReader r)
        {
            belowHealthFraction = r.Float("belowHealthFraction", 0.05f, 1f, "wirkt unter diesem Lebensanteil");
            damageFactor = r.Float("damageFactor", 1f, 3f, "Schadensfaktor");
            speedFactor = r.Float("speedFactor", 1f, 2f, "Tempofaktor");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            if (owner.HealthFraction >= belowHealthFraction)
            {
                return;
            }

            if (sheet.Stat == Stat.Damage)
            {
                sheet.Multiply(StatSourceKind.Temporary, slot.SourceName, damageFactor);
            }
            else if (sheet.Stat == Stat.MoveSpeed)
            {
                sheet.Multiply(StatSourceKind.Temporary, slot.SourceName, speedFactor);
            }
        }
    }
}
