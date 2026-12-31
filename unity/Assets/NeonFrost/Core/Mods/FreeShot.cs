using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Mancher Schuss kostet keine Munition; gewürfelt wird im WeaponSystem.</summary>
    internal sealed class FreeShot : Passive
    {
        private readonly float chance;

        public FreeShot(FieldReader r)
        {
            chance = r.Float("chance", 0f, 1f, "Anteil der Schüsse");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            if (sheet.Stat == Stat.FreeShotChance)
            {
                sheet.Add(StatSourceKind.Permanent, slot.SourceName, chance);
            }
        }
    }
}
