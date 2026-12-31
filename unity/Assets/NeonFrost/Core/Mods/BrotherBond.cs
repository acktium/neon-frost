using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Stärkt, solange der andere Bruder stehend in der Nähe ist. Allein bringt es nichts.</summary>
    internal sealed class BrotherBond : Passive
    {
        private readonly float rangePx;
        private readonly float damageFactor;
        private readonly float damageTakenFactor;

        public BrotherBond(FieldReader r)
        {
            rangePx = r.Float("rangePx", 50f, 1000f, "größter Abstand der Brüder");
            damageFactor = r.Float("damageFactor", 1f, 3f, "Schadensfaktor");
            damageTakenFactor = r.Float("damageTakenFactor", 0.1f, 1f, "Faktor auf erlittenen Schaden");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            float factor = sheet.Stat == Stat.Damage ? damageFactor : sheet.Stat == Stat.DamageTaken ? damageTakenFactor : 1f;
            if (factor != 1f && IsBrotherNear(floor, owner))
            {
                sheet.Multiply(StatSourceKind.Temporary, slot.SourceName, factor);
            }
        }

        private bool IsBrotherNear(FloorState floor, Actor owner)
        {
            foreach (Player player in floor.PlayerList)
            {
                if (player.Id != owner.Id && player.IsStanding && Vec2.Distance(player.Pos, owner.Pos) <= rangePx)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
