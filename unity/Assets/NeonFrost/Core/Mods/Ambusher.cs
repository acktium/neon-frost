using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Hebt den Überraschungsfaktor gegen Ahnungslose auf einen festen Wert.</summary>
    internal sealed class Ambusher : Passive
    {
        private readonly float damageFactor;

        public Ambusher(FieldReader r)
        {
            damageFactor = r.Float("damageFactor", 1f, 5f, "Überraschungsfaktor");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            if (sheet.Stat == Stat.UnawareDamage && sheet.Value > 0f && damageFactor > sheet.Value)
            {
                sheet.Multiply(StatSourceKind.Permanent, slot.SourceName, damageFactor / sheet.Value);
            }
        }
    }
}
