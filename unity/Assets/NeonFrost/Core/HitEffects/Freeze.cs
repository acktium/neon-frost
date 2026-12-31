using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>Friert die getroffene Figur sofort ein; Bosse und Cyberpsychos werden stattdessen langsamer.</summary>
    internal sealed class Freeze : HitEffect
    {
        private readonly float freezeSeconds;
        private readonly float bossSlowSeconds;

        public Freeze(FieldReader r)
        {
            freezeSeconds = r.Float("freezeSeconds", 0.5f, 10f, "Dauer des Einfrierens");
            bossSlowSeconds = r.Float("bossSlowSeconds", 0f, 10f, "Dauer der Verlangsamung bei Bossen und Cyberpsychos");
        }

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            if (!(input.Target is Npc npc))
            {
                return;
            }

            if (HitReaction.ResistsFreezing(npc))
            {
                StatusService.StartWithStrength(c, npc, StatusKind.Slowed, bossSlowSeconds, c.Tuning.Combat.ChillSpeedFactor,
                    input.SourceId, input.Side);
                return;
            }

            StatusService.Start(c, npc, StatusKind.Frozen, freezeSeconds, input.SourceId, input.Side);
        }
    }
}
