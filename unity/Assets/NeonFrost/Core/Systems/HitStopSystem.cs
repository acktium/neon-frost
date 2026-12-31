using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt den Trefferstopp: Solange er läuft, geht die ganze Welt nur mit hitStopTimeFactor weiter (FloorContext.Dt).
    /// Wann einer beginnt, entscheidet AfterHit nach tuning/feedback: Krit, Schlag, starker Einzelschuss, Tod. Dauerfeuer löst
    /// keinen aus, außer wenn ein besonderer Gegner fällt.
    /// </summary>
    internal static class HitStopSystem
    {
        internal static void Step(FloorContext c)
        {
            HitStopState stop = c.Floor.HitStop;
            c.TimeFactor = stop.Left > 0f ? c.Tuning.Feedback.HitStopTimeFactor : 1f;
            stop.Left = MathF.Max(0f, stop.Left - Sim.Dt);
            stop.GapLeft = MathF.Max(0f, stop.GapLeft - c.Dt);
        }

        /// <summary>Bittet um einen Trefferstopp. Zu dicht aufeinander oder länger als erlaubt gibt es keinen.</summary>
        internal static void Request(FloorContext c, float seconds)
        {
            HitStopState stop = c.Floor.HitStop;
            float chosen = seconds * c.Run.Options.HitStopFactor;
            if (stop.GapLeft > 0f || chosen <= 0f)
            {
                return;
            }

            stop.Left = MathF.Min(chosen, c.Tuning.Feedback.HitStopMaxSeconds);
            stop.GapLeft = c.Tuning.Feedback.HitStopGapSeconds;
            c.Emit(new SimEvent(SimEventKind.HitStop, amount: stop.Left));
        }

        /// <summary>Prüft nach jedem Treffer eines Bruders an einem Gegner, ob er einen Trefferstopp wert ist.</summary>
        internal static void AfterHit(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            if (!result.IsApplied || request.Side != SourceSide.Brother || !(target is Npc npc)
                || (request.Flags & HitFlags.OverTime) != 0)
            {
                return;
            }

            bool isRapid = request.Weapon != null && request.Weapon.AttacksPerSecond >= c.Tuning.Combat.RapidAttacksPerSecond;
            bool isKill = result.IsLethal && npc.Health <= 0f;
            FeedbackTuning feedback = c.Tuning.Feedback;
            if (isRapid)
            {
                Request(c, isKill && IsSpecial(npc) ? feedback.HitStopRapidKillSeconds : 0f);
                return;
            }

            Request(c, isKill ? SecondsForKill(feedback, npc, request) : SecondsForHit(feedback, request, result));
        }

        private static float SecondsForHit(FeedbackTuning feedback, in HitRequest request, in HitResult result)
        {
            float lost = result.HealthLost + result.ShieldLost;
            float seconds = (request.Flags & HitFlags.Crit) != 0 ? feedback.HitStopCritSeconds : 0f;
            if ((request.Flags & HitFlags.Melee) != 0)
            {
                return MathF.Max(seconds, lost >= feedback.StrongMeleeDamage
                    ? feedback.HitStopStrongMeleeSeconds
                    : feedback.HitStopMeleeSeconds);
            }

            for (int i = 0; i < feedback.HitStopShotByDamage.Count; i++)
            {
                IReadOnlyList<float> row = feedback.HitStopShotByDamage[i];
                seconds = lost >= row[0] ? MathF.Max(seconds, row[1]) : seconds;
            }

            return seconds;
        }

        private static float SecondsForKill(FeedbackTuning feedback, Npc npc, in HitRequest request)
        {
            bool isHeavy = (request.Flags & (HitFlags.Melee | HitFlags.Explosion)) != 0
                || request.Weapon != null && request.Weapon.FeelsHeavy || IsSpecial(npc);
            return isHeavy ? feedback.HitStopHeavyKillSeconds : feedback.HitStopKillSeconds;
        }

        private static bool IsSpecial(Npc npc)
        {
            return npc.IsElite || npc.IsBoss || npc.Faction == Faction.Psycho;
        }
    }
}
