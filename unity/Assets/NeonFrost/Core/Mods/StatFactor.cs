using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Mods
{
    /// <summary>Multipliziert einen Wert des Trägers.</summary>
    internal sealed class StatFactor : Passive
    {
        private readonly Stat stat;
        private readonly float factor;

        public StatFactor(FieldReader r)
        {
            stat = (Stat)r.Enum<StatKind>("stat", "veränderter Wert");
            factor = r.Float("factor", 0.05f, 5f, "Faktor");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            if (sheet.Stat == stat)
            {
                sheet.Multiply(StatSourceKind.Permanent, slot.SourceName, factor);
            }
        }
    }
}
