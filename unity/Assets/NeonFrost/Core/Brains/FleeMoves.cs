using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>Führt die Flucht: weg von der Gefahr, um Hindernisse herum, bis die Zeit um ist.</summary>
    internal static class FleeMoves
    {
        // Wegsuche der Flucht: Vorausblick, Abstand der Entscheidungen und Zahl der geprüften Richtungen.
        private const float LookAheadPx = 90f;
        private const int Directions = 8;

        /// <summary>Beginnt oder verlängert eine Flucht; Verbündete und Kämpfer im Kampf fliehen nicht.</summary>
        public static void Begin(FloorContext c, Npc npc, Vec2 danger, float seconds)
        {
            NpcBrainState brain = npc.Brain;
            if (npc.IsAlly || brain.Mood == NpcMood.Combat || c.Blocks.Brain(npc.Kind)?.CanFlee(npc) != true)
            {
                return;
            }

            if (brain.Mood != NpcMood.Flee)
            {
                AttackDirector.CancelAll(c, npc.Id);
                Barks.TrySay(c, npc, Barks.Flee);
                brain.Mood = NpcMood.Flee;
                brain.MoodLeft = 0f;
                brain.ThinkLeft = 0f;
            }

            brain.MoodLeft = System.MathF.Max(brain.MoodLeft, seconds);
            brain.LastKnownPos = danger;
        }

        public static void Step(FloorContext c, Npc npc)
        {
            NpcBrainState brain = npc.Brain;
            brain.MoodLeft -= c.Dt;
            if (brain.MoodLeft <= 0f)
            {
                brain.Mood = NpcMood.Calm;
                brain.LastKnownPos = npc.Pos;
                return;
            }

            brain.ThinkLeft -= c.Dt;
            if (brain.ThinkLeft <= 0f)
            {
                brain.ThinkLeft = c.Tuning.Behavior.FleeRethinkSeconds;
                brain.SpecialDirection = FindWayOut(c, npc, brain.LastKnownPos);
            }

            brain.WantedVelocity = brain.SpecialDirection * (npc.SpeedPxPerSecond * c.Tuning.Enemies.FleeSpeedFactor);
            CombatMoves.FaceWalk(npc);
        }

        private static Vec2 FindWayOut(FloorContext c, Npc npc, Vec2 danger)
        {
            Vec2 away = npc.Pos - danger;
            float start = away.LengthSquared > 0f ? away.Angle : 0f;
            Vec2 best = Vec2.Zero;
            float bestDistance = 0f;
            for (int i = 0; i < Directions; i++)
            {
                Vec2 direction = Vec2.FromAngle(start + i * MathUtil.TwoPi / Directions);
                Vec2 goal = npc.Pos + direction * LookAheadPx;
                float distance = Vec2.Distance(goal, danger);
                if (distance > bestDistance && Collision.IsFree(c.Floor, goal, npc.Radius, npc.IsFlying)
                    && Collision.IsFree(c.Floor, npc.Pos + direction * (LookAheadPx * 0.5f), npc.Radius, npc.IsFlying))
                {
                    best = direction;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
