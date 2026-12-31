using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Führt die Suche: zum gemeldeten Ort gehen, umsehen, dann einige Punkte ringsum abgehen, verdeckte zuerst. Danach ist
    /// Ruhe; so lohnt sich Entkommen.
    /// </summary>
    internal static class SearchMoves
    {
        // Ab hier gilt ein Suchpunkt als erreicht; so viele Kandidaten liegen auf jedem Kreis.
        private const float ArrivePx = 30f;
        private const int CandidatesPerRing = 8;

        /// <summary>Beginnt oder erneuert die Suche an einem Ort. Kämpfende und Fliehende lassen sich nicht ablenken.</summary>
        public static void Begin(FloorContext c, Npc npc, Vec2 pos, float seconds)
        {
            NpcBrainState brain = npc.Brain;
            if (brain.Mood == NpcMood.Combat || brain.Mood == NpcMood.Flee)
            {
                return;
            }

            brain.Mood = NpcMood.Search;
            brain.MoodLeft = seconds;
            brain.LastKnownPos = pos;
            brain.TargetId = 0;
            brain.PatrolIndex = 0;
            brain.LookLeft = 0f;
            brain.ThinkLeft = c.Tuning.Behavior.SearchTravelMaxSeconds;
            brain.RepathLeft = 0f;
        }

        public static void Step(FloorContext c, Npc npc)
        {
            NpcBrainState brain = npc.Brain;
            StealthTuning stealth = c.Tuning.Stealth;
            if (brain.LookLeft > 0f)
            {
                LookAround(c, npc, stealth.SearchLookSeconds);
                brain.MoodLeft -= c.Dt;
                if (brain.LookLeft <= 0f && (brain.MoodLeft <= 0f || !TryNextPoint(c, npc)))
                {
                    End(c, npc);
                }

                return;
            }

            brain.ThinkLeft -= c.Dt;
            brain.MoodLeft -= brain.PatrolIndex > 0 ? c.Dt : 0f;
            if (Vec2.Distance(npc.Pos, brain.LastKnownPos) <= ArrivePx || brain.ThinkLeft <= 0f || brain.StuckSeconds > 1f)
            {
                brain.LookLeft = stealth.SearchLookSeconds;
                brain.StuckSeconds = 0f;
                return;
            }

            CombatMoves.WalkTo(c, npc, brain.LastKnownPos, brain.PatrolIndex == 0 ? 1f : stealth.PatrolSpeedFactor);
            CombatMoves.FaceWalk(npc);
        }

        /// <summary>Beendet die Suche; ohne laufenden Alarm lässt auch die Wachsamkeit nach.</summary>
        private static void End(FloorContext c, Npc npc)
        {
            npc.Brain.Mood = NpcMood.Calm;
            npc.Brain.PatrolIndex = 0;
            npc.Brain.IsAlerted = c.Floor.Alarm.IsActive && npc.Brain.IsAlerted;
        }

        private static void LookAround(FloorContext c, Npc npc, float total)
        {
            NpcBrainState brain = npc.Brain;
            float before = MathF.Sin((1f - brain.LookLeft / total) * MathUtil.TwoPi);
            brain.LookLeft -= c.Dt;
            float after = MathF.Sin((1f - brain.LookLeft / total) * MathUtil.TwoPi);
            npc.Facing = npc.Facing.Rotate((after - before) * c.Tuning.Behavior.SearchLookRadians).Normalized;
        }

        private static bool TryNextPoint(FloorContext c, Npc npc)
        {
            StealthTuning stealth = c.Tuning.Stealth;
            NpcBrainState brain = npc.Brain;
            if (brain.PatrolIndex >= stealth.SearchPoints)
            {
                return false;
            }

            float radius = brain.PatrolIndex % 2 == 0 ? stealth.SearchRadiusNearPx : stealth.SearchRadiusFarPx;
            float start = c.Ai.Range(0f, MathUtil.TwoPi);
            Vec2 visible = npc.Pos;
            for (int i = 0; i < CandidatesPerRing; i++)
            {
                Vec2 spot = brain.LastKnownPos + Vec2.FromAngle(start + i * MathUtil.TwoPi / CandidatesPerRing, radius);
                if (!Collision.IsFree(c.Floor, spot, npc.Radius, npc.IsFlying))
                {
                    continue;
                }

                visible = spot;
                if (!LineOfSight.IsClear(c.Floor, npc.Pos, spot))
                {
                    break;
                }
            }

            brain.LastKnownPos = visible;
            brain.PatrolIndex++;
            brain.ThinkLeft = c.Tuning.Behavior.SearchTravelMaxSeconds * 0.5f;
            brain.RepathLeft = 0f;
            return true;
        }
    }
}
