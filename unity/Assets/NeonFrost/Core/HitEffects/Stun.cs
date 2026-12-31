using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>
    /// Betäubt die getroffene Figur, durch Verbündete nur kurz (tuning/enemies); Bosse nie und die Brüder nie: Festgehalten
    /// zu werden, wäre unfair.
    /// </summary>
    internal sealed class Stun : HitEffect
    {
        private readonly float seconds;

        public Stun(FieldReader r)
        {
            seconds = r.Float("seconds", 0.1f, 5f, "Dauer der Betäubung");
        }

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            if (input.Target is Npc npc && !npc.IsBoss)
            {
                float held = input.Side == SourceSide.Ally ? c.Tuning.Enemies.AllyStunSeconds : seconds;
                StatusService.Start(c, npc, StatusKind.Stunned, held, input.SourceId, input.Side);
            }
        }
    }
}
