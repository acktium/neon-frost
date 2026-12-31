using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Verrechnet Treffer ohne Waffe: Fähigkeiten, EMP, Tesla-Haut. Schock betäubt dabei kurz, wie im ganzen Spiel.</summary>
    internal static class AbilityHit
    {
        public static HitResult Apply(FloorContext c, Actor target, in HitRequest request)
        {
            HitResult result = DamageService.Apply(c, target, request);
            if (request.Type == DamageType.Shock && result.IsApplied && target.IsStanding)
            {
                CombatTuning combat = c.Tuning.Combat;
                float seconds = target.Body == BodyKind.Robot ? combat.ShockStunRobotSeconds : combat.ShockStunPersonSeconds;
                StatusService.Start(c, target, StatusKind.Stunned, seconds, request.SourceId, request.Side);
            }

            return result;
        }

        /// <summary>Seite, auf der eine Figur Schaden verursacht.</summary>
        public static SourceSide SideOf(Actor actor)
        {
            return actor is Player ? SourceSide.Brother : ((Npc)actor).IsAlly ? SourceSide.Ally : SourceSide.Npc;
        }
    }
}
