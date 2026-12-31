using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Schritte machen keinen Lärm.</summary>
    internal sealed class SilentSteps : Passive
    {
        public SilentSteps(FieldReader r)
        {
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            if (sheet.Stat == Stat.StepNoise)
            {
                sheet.Multiply(StatSourceKind.Permanent, slot.SourceName, 0f);
            }
        }
    }
}
