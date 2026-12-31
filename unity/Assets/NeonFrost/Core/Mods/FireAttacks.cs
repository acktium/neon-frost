using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Jeder Angriff setzt das Opfer in Brand; Dauer und Schaden stehen in tuning/combat.</summary>
    internal sealed class FireAttacks : Passive
    {
        public FireAttacks(FieldReader r)
        {
        }

        public override void AfterHitDealt(FloorContext c, Actor owner, PassiveSlot slot, Actor target, in HitRequest request,
            in HitResult result)
        {
            // Der Brand selbst zündet nicht noch einmal, sonst hörte er nie auf.
            if (result.IsApplied && (request.Flags & HitFlags.OverTime) == 0)
            {
                CombatTuning combat = c.Tuning.Combat;
                float seconds = target is Player ? combat.PlayerBurnSeconds : combat.BurnSeconds;
                StatusService.Start(c, target, StatusKind.Burning, seconds, owner.Id, request.Side);
            }
        }
    }
}
