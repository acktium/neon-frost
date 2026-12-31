using System;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Bewegt alle Figuren außer den Brüdern: weich zur gewünschten Geschwindigkeit, dann Rückstoß, dann Mindestabstand.
    /// Wer angesagt hat, taumelt oder nicht handeln kann, steht sofort still. Wer festhängt, weicht kurz zur Seite aus.
    /// </summary>
    internal static class MovementSystem
    {
        // Schiebt je Schritt nur einen Teil der Überlappung weg, damit Gruppen nicht zittern.
        private const float SeparationShare = 0.25f;

        // Legt eine Figur weniger als diesen Anteil ihres gewollten Wegs zurück, hängt sie fest.
        private const float StuckShare = 0.25f;

        internal static void Step(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (!npc.IsStanding || !npc.IsBoss && !Activity.IsNearBrothers(c, npc.Pos))
                {
                    npc.Velocity = Vec2.Zero;
                    continue;
                }

                Walk(c, npc);
                MotionService.StepKnockback(c, npc);
                if (npc.IsBoss)
                {
                    BossBody.Block(c, npc);
                }
            }

            KeepApart(c);
            RunCounters.AfterMove(c);
        }

        private static void Walk(FloorContext c, Npc npc)
        {
            NpcBrainState brain = npc.Brain;
            if (npc.Status.IsDisabled || brain.Plan != null || npc.Status.FlinchLeft > 0f)
            {
                npc.Velocity = Vec2.Zero;
                return;
            }

            if (brain.DashVelocity.LengthSquared > 0f)
            {
                npc.Velocity = brain.DashVelocity;
                MotionService.Move(c, npc, npc.Velocity * c.Dt);
                return;
            }

            EnemyTuning tuning = c.Tuning.Enemies;
            float rate = brain.Mood == NpcMood.Combat ? tuning.CombatSmoothingPerSecond : tuning.CalmSmoothingPerSecond;
            Vec2 wanted = Sidestep(c, npc, brain.WantedVelocity * SpeedFactor(c, npc));
            wanted = wanted.ClampLength(c.Tuning.Calm.MaxSpeedPxPerSecond);
            rate *= wanted.LengthSquared < npc.Velocity.LengthSquared ? c.Tuning.Behavior.BrakeFactor : 1f;
            npc.Velocity += (wanted - npc.Velocity) * (1f - MathF.Exp(-rate * c.Dt));
            Vec2 moved = MotionService.Move(c, npc, npc.Velocity * c.Dt);
            CountStuck(c, npc, wanted, moved);
        }

        private static Vec2 Sidestep(FloorContext c, Npc npc, Vec2 wanted)
        {
            return npc.Brain.StuckSeconds > c.Tuning.Behavior.SidestepAfterSeconds
                ? wanted + wanted.Perpendicular * (npc.Brain.StrafeSign * c.Tuning.Behavior.SidestepFactor)
                : wanted;
        }

        /// <summary>Zählt hoch, solange sie laufen will und kaum vorankommt, und langsam wieder herunter.</summary>
        private static void CountStuck(FloorContext c, Npc npc, Vec2 wanted, Vec2 moved)
        {
            bool isStuck = wanted.LengthSquared > 1f && moved.Length < wanted.Length * c.Dt * StuckShare;
            float change = isStuck ? c.Dt : -c.Dt * 0.5f;
            npc.Brain.StuckSeconds = MathUtil.Clamp(npc.Brain.StuckSeconds + change, 0f, c.Tuning.Behavior.StuckMaxSeconds);
        }

        private static float SpeedFactor(FloorContext c, Npc npc)
        {
            float factor = npc.Status.Has(StatusKind.Chilled) ? c.Tuning.Combat.ChillSpeedFactor : 1f;
            factor *= WeatherSystem.SpeedFactor(c.Tuning.Weather, c.Floor, npc.Pos);
            return npc.Status.Has(StatusKind.Slowed) ? factor * npc.Status.SlowFactor : factor;
        }

        private static void KeepApart(FloorContext c)
        {
            float distance = c.Tuning.Enemies.BodyDistancePx;
            for (int i = 0; i < c.Floor.NpcList.Count; i++)
            {
                Npc a = c.Floor.NpcList[i];
                if (!a.IsStanding || !Activity.IsNearBrothers(c, a.Pos))
                {
                    continue;
                }

                for (int j = i + 1; j < c.Floor.NpcList.Count; j++)
                {
                    Npc b = c.Floor.NpcList[j];
                    Vec2 offset = b.Pos - a.Pos;
                    if (b.IsStanding && offset.LengthSquared < distance * distance && offset.LengthSquared > 0f)
                    {
                        Vec2 push = offset.Normalized * ((distance - offset.Length) * SeparationShare);
                        Shove(c, a, -push);
                        Shove(c, b, push);
                    }
                }
            }
        }

        private static void Shove(FloorContext c, Npc npc, Vec2 push)
        {
            if (!npc.IsBoss && npc.Brain.Plan == null)
            {
                MotionService.Move(c, npc, push);
            }
        }
    }
}
