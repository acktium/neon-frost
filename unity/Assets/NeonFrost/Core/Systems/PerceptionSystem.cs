using System;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Entscheidet, was Figuren sehen und hören: Im Sichtkegel wächst der Verdacht, erst danach ist ein Bruder entdeckt;
    /// Lärm lenkt zur Quelle. Die Rechnung zur Sicht steht in PerceptionSight, das Hören in PerceptionHearing, Ziele unter
    /// Figuren in PerceptionTargets.
    /// </summary>
    internal static class PerceptionSystem
    {
        internal static void Step(FloorContext c)
        {
            c.Floor.Alarm.WarnPauseLeft = MathF.Max(0f, c.Floor.Alarm.WarnPauseLeft - c.Dt);
            foreach (Npc npc in c.Floor.NpcList)
            {
                Brain brain = npc.IsBoss ? null : c.Blocks.Brain(npc.Kind);
                if (brain == null || !npc.IsStanding || npc.Status.IsDisabled || !Activity.IsNearBrothers(c, npc.Pos))
                {
                    continue;
                }

                if (brain.IsFighter)
                {
                    PerceptionHearing.Hear(c, npc);
                    LookForBrothers(c, npc);
                    PerceptionTargets.Look(c, npc);
                }
            }

            LampTraces.Step(c);
            AlarmReinforcement.CollectNoise(c);
            c.Floor.NoiseList.Clear();
        }

        /// <summary>Ist dieses Ziel gerade zu sehen? Nur Lesefunktion.</summary>
        internal static bool CanSee(FloorContext c, Npc npc, Actor target)
        {
            return PerceptionSight.CanSee(c, npc, target);
        }

        private static void LookForBrothers(FloorContext c, Npc npc)
        {
            Player seen = FactionRules.IsHostileToBrothers(c, npc) ? PerceptionSight.FindNearestVisible(c, npc) : null;
            NpcBrainState brain = npc.Brain;
            bool isFightingBrother = brain.Mood == NpcMood.Combat && c.Floor.FindActor(brain.TargetId) is Player;
            if (seen == null)
            {
                brain.SecondsSinceSeen += isFightingBrother ? c.Dt : 0f;
                float decay = c.Floor.FindActor(brain.SuspectId) is Player suspect && suspect.IsHidden
                    ? c.Tuning.Hideout.SuspicionDecayFactor : 1f;
                brain.Suspicion = MathF.Max(0f, brain.Suspicion - c.Dt * decay / c.Tuning.Stealth.SuspicionDecaySeconds);
                return;
            }

            if (brain.Mood == NpcMood.Combat)
            {
                if (isFightingBrother)
                {
                    KeepTrack(c, npc, seen);
                }

                return;
            }

            if (brain.Mood == NpcMood.Flee)
            {
                return;
            }

            brain.SuspectId = seen.Id;
            brain.Suspicion = MathF.Min(1f, brain.Suspicion + c.Dt / PerceptionSight.DetectSeconds(c, npc, seen));
            if (brain.Suspicion >= 1f)
            {
                // Wer im Sperrbereich ertappt wird, wird auch jenseits der Tür verfolgt.
                brain.IsAlerted |= npc.Faction == Faction.Corp;
                CombatMoves.EnterCombat(c, npc, seen);
                AlarmCalls.Begin(c, npc, seen.Pos);
            }
            else if (brain.Suspicion >= c.Tuning.Stealth.StareAtSuspicion)
            {
                TurnTo(c, npc, seen.Pos);
                WarnTrespasser(c, npc);
            }
        }

        /// <summary>Bevor eine arglose Wache im Sperrbereich ernst macht, ruft sie einmal: Noch kann er gehen.</summary>
        private static void WarnTrespasser(FloorContext c, Npc npc)
        {
            StealthTuning stealth = c.Tuning.Stealth;
            if (npc.Brain.Suspicion >= stealth.RestrictedWarnAtSuspicion && c.Floor.Alarm.WarnPauseLeft <= 0f
                && FactionRules.ReasonOf(c, npc) == AttackReasons.Trespassing && Barks.TrySay(c, npc, Barks.RestrictedWarning))
            {
                c.Floor.Alarm.WarnPauseLeft = stealth.RestrictedWarnPauseSeconds;
            }
        }

        /// <summary>Ein Kämpfer behält sein Ziel im Blick; verliert er es und sieht dafür den anderen Bruder, nimmt er diesen.</summary>
        private static void KeepTrack(FloorContext c, Npc npc, Player seen)
        {
            NpcBrainState brain = npc.Brain;
            Actor target = c.Floor.FindActor(brain.TargetId);
            if (target != null && target.IsStanding && PerceptionSight.CanSee(c, npc, target))
            {
                brain.SecondsSinceSeen = 0f;
                brain.LastKnownPos = target.Pos;
                return;
            }

            brain.SecondsSinceSeen += c.Dt;
            if (seen.Id != brain.TargetId && brain.Plan == null)
            {
                AttackDirector.CancelAll(c, npc.Id);
                brain.TargetId = seen.Id;
                brain.SecondsSinceSeen = 0f;
                brain.LastKnownPos = seen.Pos;
            }
        }

        private static void TurnTo(FloorContext c, Npc npc, Vec2 pos)
        {
            Vec2 offset = pos - npc.Pos;
            if (offset.LengthSquared > 0f)
            {
                float turn = MathUtil.WrapAngle(offset.Angle - npc.Facing.Angle);
                float most = c.Tuning.Behavior.StareTurnRadiansPerSecond * c.Dt;
                npc.Facing = npc.Facing.Rotate(MathUtil.Clamp(turn, -most, most)).Normalized;
            }
        }
    }

    /// <summary>Beantwortet, ob etwas nah genug an einem Bruder ist, um mitzuspielen; alles Fernere ruht.</summary>
    internal static class Activity
    {
        public static bool IsNearBrothers(FloorContext c, Vec2 pos)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (MathF.Abs(player.Pos.X - pos.X) <= c.Tuning.Enemies.ActiveHalfWidthPx
                    && MathF.Abs(player.Pos.Y - pos.Y) <= c.Tuning.Enemies.ActiveHalfHeightPx)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
