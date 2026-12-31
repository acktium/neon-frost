using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>
    /// Sammelt Kälte an der getroffenen Figur und friert sie ab einer Schwelle ein. Bosse und Cyberpsychos erreichen die
    /// Schwelle nie: Sie bleiben nur langsam. Zwischen den Treffern vergeht Kälte mit der Zeit (TimerSystem).
    /// </summary>
    internal sealed class Chill : HitEffect
    {
        private readonly float chillSeconds;
        private readonly float freezeAtChillSeconds;
        private readonly float freezeSeconds;

        public Chill(FieldReader r)
        {
            chillSeconds = r.Float("chillSeconds", 0.1f, 5f, "Kälte je Treffer");
            freezeAtChillSeconds = r.Float("freezeAtChillSeconds", 0.1f, 10f, "gesammelte Kälte, ab der das Ziel einfriert");
            freezeSeconds = r.Float("freezeSeconds", 0.5f, 10f, "Dauer des Einfrierens");
        }

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            if (!(input.Target is Npc npc) || !npc.IsStanding)
            {
                return;
            }

            float chill = MathF.Min(freezeAtChillSeconds, npc.Status.ChillStack + chillSeconds);
            bool isFull = chill >= freezeAtChillSeconds && !HitReaction.ResistsFreezing(npc);
            if (isFull && StatusService.Start(c, npc, StatusKind.Frozen, freezeSeconds, input.SourceId, input.Side))
            {
                npc.Status.ChillStack = 0f;
                StatusService.End(c, npc, StatusKind.Chilled);
                return;
            }

            npc.Status.ChillStack = chill;
            StatusService.Start(c, npc, StatusKind.Chilled, chill, input.SourceId, input.Side);
        }
    }
}
