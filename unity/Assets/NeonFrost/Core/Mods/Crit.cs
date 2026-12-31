using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Gibt Angriffen eine Chance auf mehr Schaden; der gemeinsame Schadensdeckel gilt weiter.</summary>
    internal sealed class Crit : Passive
    {
        private readonly float chance;
        private readonly float damageFactor;

        public Crit(FieldReader r)
        {
            chance = r.Float("chance", 0f, 1f, "Anteil der Treffer");
            damageFactor = r.Float("damageFactor", 1f, 5f, "Schadensfaktor");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            if (sheet.Stat == Stat.CritChance)
            {
                sheet.Add(StatSourceKind.Permanent, slot.SourceName, chance);
            }
            else if (sheet.Stat == Stat.CritDamage)
            {
                sheet.Multiply(StatSourceKind.Permanent, slot.SourceName, damageFactor);
            }
        }
    }
}
