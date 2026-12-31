using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>Schläfert Menschen ein, Gepanzerte kürzer. Roboter, Bosse und Cyberpsychos sind immun, die Brüder auch.</summary>
    internal sealed class Sleep : HitEffect
    {
        private readonly float fleshSeconds;
        private readonly float armorSeconds;

        public Sleep(FieldReader r)
        {
            fleshSeconds = r.Float("fleshSeconds", 0f, 60f, "Schlafdauer ohne Panzerung");
            armorSeconds = r.Float("armorSeconds", 0f, 60f, "Schlafdauer mit Panzerung");
        }

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            if (input.Target is Npc npc && npc.Body != BodyKind.Robot && !HitReaction.ResistsFreezing(npc))
            {
                float seconds = npc.Body == BodyKind.Armor ? armorSeconds : fleshSeconds;
                StatusService.Start(c, npc, StatusKind.Asleep, seconds, input.SourceId, input.Side);
            }
        }
    }
}
