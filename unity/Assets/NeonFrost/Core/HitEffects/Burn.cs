using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>
    /// Verlängert den Brand der getroffenen Figur mit jedem Treffer bis zu einer Obergrenze. Den Schaden macht TimerSystem im
    /// Takt. Für die Brüder gilt stattdessen die feste Branddauer aus tuning/combat (HitReaction).
    /// </summary>
    internal sealed class Burn : HitEffect
    {
        private readonly float secondsPerHit;
        private readonly float maxSeconds;

        public Burn(FieldReader r)
        {
            secondsPerHit = r.Float("secondsPerHit", 0.01f, 10f, "Branddauer, die ein Treffer dazugibt");
            maxSeconds = r.Float("maxSeconds", 0.1f, 20f, "längste Branddauer durch diese Waffe");
        }

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            if (input.Target is Npc npc)
            {
                float seconds = MathF.Min(maxSeconds, npc.Status.Left(StatusKind.Burning) + secondsPerHit);
                StatusService.Start(c, npc, StatusKind.Burning, seconds, input.SourceId, input.Side);
            }
        }
    }
}
