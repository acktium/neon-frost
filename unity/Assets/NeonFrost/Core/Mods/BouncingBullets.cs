using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Lässt Kugeln ohne eigenen Abpraller von Wänden abprallen.</summary>
    internal sealed class BouncingBullets : Passive
    {
        private readonly int bounces;

        public BouncingBullets(FieldReader r)
        {
            bounces = r.Int("bounces", 1, 5, "Abpraller");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            if (sheet.Stat == Stat.ExtraBounces)
            {
                sheet.Add(StatSourceKind.Permanent, slot.SourceName, bounces);
            }
        }
    }
}
