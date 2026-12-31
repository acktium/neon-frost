using System;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Führt alles außerhalb des Kampfs: stehen, schlendern, Wache halten, Runde gehen, suchen, fliehen, den Brüdern folgen.
    /// Was eine Figur in Ruhe tut, steht in der Leveldatei.
    /// </summary>
    internal static class CalmMoves
    {
        // So weit darf sie von ihrem Platz abkommen, bevor sie zurückgeht.
        private const float HomePx = 30f;

        // Reine Umrechnung von Grad ins Bogenmaß.
        private const float HalfCircleDegrees = 180f;

        public static void Step(FloorContext c, Npc npc)
        {
            if (npc.Brain.Mood == NpcMood.Flee)
            {
                FleeMoves.Step(c, npc);
            }
            else if (npc.IsAlly)
            {
                AllyMoves.Follow(c, npc);
            }
            else if (npc.Brain.Mood == NpcMood.Search)
            {
                SearchMoves.Step(c, npc);
            }
            else
            {
                Rest(c, npc);
            }
        }

        private static void Rest(FloorContext c, Npc npc)
        {
            // Wer jemanden Verdächtiges anstarrt, bleibt dabei stehen.
            if (npc.Brain.Suspicion >= c.Tuning.Stealth.StareAtSuspicion)
            {
                return;
            }

            switch (npc.Origin.Behavior)
            {
                case SpawnBehavior.Wander:
                    Wander(c, npc);
                    break;
                case SpawnBehavior.Guard:
                    Guard(c, npc);
                    break;
                case SpawnBehavior.Patrol when npc.Origin.PatrolPoints.Count > 0:
                    Patrol(c, npc);
                    break;
                default:
                    GoHome(c, npc);
                    break;
            }
        }

        /// <summary>Geht zu ihrem Platz zurück; wahr, wenn sie dort steht.</summary>
        public static bool GoHome(FloorContext c, Npc npc)
        {
            if (Vec2.Distance(npc.Pos, npc.Origin.Home) <= HomePx)
            {
                npc.Brain.ThinkLeft = c.Tuning.Behavior.ReturnAfterSeconds;
                return true;
            }

            npc.Brain.ThinkLeft -= c.Dt;
            if (npc.Brain.ThinkLeft > 0f)
            {
                return false;
            }

            CombatMoves.WalkTo(c, npc, npc.Origin.Home, c.Tuning.Stealth.ReturnSpeedFactor);
            CombatMoves.FaceWalk(npc);
            return false;
        }

        public static void Wander(FloorContext c, Npc npc)
        {
            NpcBrainState brain = npc.Brain;
            brain.ThinkLeft -= c.Dt;
            if (brain.ThinkLeft <= 0f)
            {
                BehaviorTuning behavior = c.Tuning.Behavior;
                brain.ThinkLeft = c.Ai.Range(behavior.WanderMinSeconds, behavior.WanderMaxSeconds);
                float angle = c.Ai.Range(0f, MathUtil.TwoPi);
                float walkPx = c.Ai.Range(behavior.WanderMinPx, behavior.WanderMaxPx);
                Vec2 goal = npc.Pos + Vec2.FromAngle(angle, walkPx);
                bool isAllowed = Collision.IsFree(c.Floor, goal, npc.Radius, npc.IsFlying)
                    && c.Floor.RoomAt(goal) == c.Floor.RoomAt(npc.Pos) && LineOfSight.IsClear(c.Floor, npc.Pos, goal);
                brain.LastKnownPos = isAllowed ? goal : npc.Pos;
            }

            if (Vec2.Distance(npc.Pos, brain.LastKnownPos) > HomePx && brain.StuckSeconds < 1f)
            {
                CombatMoves.WalkTo(c, npc, brain.LastKnownPos, c.Tuning.Enemies.WanderSpeedFactor);
                CombatMoves.FaceWalk(npc);
            }
        }

        private static void Guard(FloorContext c, Npc npc)
        {
            if (GoHome(c, npc))
            {
                float phase = (c.Floor.Time + npc.Id) / c.Tuning.Stealth.GuardLookPeriodSeconds * MathUtil.TwoPi;
                npc.Facing = Vec2.FromAngle(npc.Origin.FacingRadians + MathF.Sin(phase) * c.Tuning.Behavior.GuardLookRadians);
            }
        }

        private static void Patrol(FloorContext c, Npc npc)
        {
            NpcBrainState brain = npc.Brain;
            StealthTuning stealth = c.Tuning.Stealth;
            if (brain.LookLeft > 0f)
            {
                LookAround(c, npc);
                return;
            }

            Vec2 point = npc.Origin.PatrolPoints[brain.PatrolIndex % npc.Origin.PatrolPoints.Count];
            brain.ThinkLeft -= c.Dt;
            if (Vec2.Distance(npc.Pos, point) <= HomePx || brain.ThinkLeft < -c.Tuning.Behavior.WaypointMaxSeconds)
            {
                brain.PatrolIndex = (brain.PatrolIndex + 1) % npc.Origin.PatrolPoints.Count;
                brain.LookLeft = stealth.PatrolPauseSeconds;
                brain.ThinkLeft = 0f;
                return;
            }

            CombatMoves.WalkTo(c, npc, point, stealth.PatrolSpeedFactor);
            CombatMoves.FaceWalk(npc);
        }

        /// <summary>Schwenkt am Wegpunkt den Blick einmal nach beiden Seiten; danach blickt sie wieder wie vorher.</summary>
        public static void LookAround(FloorContext c, Npc npc)
        {
            StealthTuning stealth = c.Tuning.Stealth;
            NpcBrainState brain = npc.Brain;
            float before = MathF.Sin(brain.LookLeft / stealth.PatrolPauseSeconds * MathUtil.TwoPi);
            brain.LookLeft = MathF.Max(0f, brain.LookLeft - c.Dt);
            float after = MathF.Sin(brain.LookLeft / stealth.PatrolPauseSeconds * MathUtil.TwoPi);
            float swing = stealth.PatrolLookDegrees * MathUtil.Pi / HalfCircleDegrees;
            npc.Facing = npc.Facing.Rotate((before - after) * swing).Normalized;
        }
    }
}
