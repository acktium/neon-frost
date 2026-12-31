using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>
    /// Sagt, was ein durchgekommener Treffer außer Schaden immer auslöst, gleich mit welcher Waffe: Zucken, Brand durch Feuer,
    /// Betäubung durch Strom. Hat die Waffe eigene Wirkungen (onHit), bestimmen allein die, wie lange Feuer brennt; Strom betäubt
    /// immer mindestens so lange, wie es in tuning/combat steht.
    /// </summary>
    internal static class HitReaction
    {
        /// <summary>Bosse und Cyberpsychos lassen sich weder einfrieren noch einschläfern.</summary>
        public static bool ResistsFreezing(Npc npc)
        {
            return npc.IsBoss || npc.Faction == Faction.Psycho;
        }

        public static void Apply(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            if (!result.IsApplied || !target.IsStanding || (request.Flags & HitFlags.OverTime) != 0)
            {
                return;
            }

            if (target is Npc npc)
            {
                Flinch(c, npc, request, result);
                BreakAnnouncement(c, npc, request);
                ReactToElement(c, npc, request);
            }
            else if (request.Type == DamageType.Fire)
            {
                StatusService.Start(c, target, StatusKind.Burning, c.Tuning.Combat.PlayerBurnSeconds, request.SourceId, request.Side);
            }
        }

        /// <summary>
        /// Jeder einzelne Treffer eines Bruders bricht den angesagten Spezialangriff eines Cyberpsychos ab, auch ein
        /// Betäubungspfeil, der ihn nicht einschläfert.
        /// </summary>
        public static void BreakAnnouncement(FloorContext c, Actor target, in HitRequest request)
        {
            if (target is Npc npc && request.Side == SourceSide.Brother)
            {
                PsychoMoves.Break(c, npc);
            }
        }

        private static void ReactToElement(FloorContext c, Npc npc, in HitRequest request)
        {
            CombatTuning combat = c.Tuning.Combat;
            bool hasOwnEffects = request.Weapon != null && request.Weapon.OnHit.Count > 0;
            if (request.Type == DamageType.Fire && !hasOwnEffects)
            {
                StatusService.Start(c, npc, StatusKind.Burning, combat.BurnSeconds, request.SourceId, request.Side);
            }
            else if (request.Type == DamageType.Shock)
            {
                float seconds = npc.Body == BodyKind.Robot ? combat.ShockStunRobotSeconds : combat.ShockStunPersonSeconds;
                StatusService.Start(c, npc, StatusKind.Stunned, seconds, request.SourceId, request.Side);
            }
        }

        /// <summary>Lässt die Figur kurz innehalten, höchstens alle flinchGapSeconds: Dauerfeuer hält niemanden fest.</summary>
        private static void Flinch(FloorContext c, Npc npc, in HitRequest request, in HitResult result)
        {
            if (npc.IsBoss || npc.Status.FlinchGapLeft > 0f)
            {
                return;
            }

            CombatTuning combat = c.Tuning.Combat;
            float fraction = (result.HealthLost + result.ShieldLost) / MathF.Max(1f, npc.MaxHealth);
            float push = MathF.Min(1f, request.Knockback / combat.FlinchFullKnockbackPxPerSecond);
            float seconds = combat.FlinchSeconds
                + MathF.Min(c.Tuning.Feedback.FlinchMaxSeconds, fraction * combat.FlinchPerHealthFraction)
                + ((request.Flags & HitFlags.Melee) != 0 ? combat.FlinchMeleeSeconds : 0f) + push * combat.FlinchKnockbackSeconds;
            float body = npc.Body == BodyKind.Armor ? combat.FlinchArmorFactor : npc.Body == BodyKind.Robot ? combat.FlinchRobotFactor : 1f;
            float psycho = npc.Faction == Faction.Psycho ? combat.FlinchPsychoFactor : 1f;
            npc.Status.FlinchLeft = seconds * body * psycho;
            npc.Status.FlinchGapLeft = c.Tuning.Feedback.FlinchGapSeconds;
        }
    }
}
