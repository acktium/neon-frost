using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Führt den Nahkampf: herandrängen, Schlag ansagen, zuschlagen, zurücktreten. Die Richtung steht mit der Ansage fest;
    /// wer zur Seite geht, wird nicht getroffen. Ohne Recht wartet er auf einem Ring um sein Ziel.
    /// </summary>
    internal static class StrikeMoves
    {
        public static void Step(FloorContext c, Npc npc, Attack attack, Actor target)
        {
            AttackPlan plan = npc.Brain.Plan;
            if (plan != null)
            {
                if (plan.IsDue)
                {
                    Strike(c, npc, attack, plan);
                }

                return;
            }

            Vec2 direction = CombatMoves.Face(npc, target.Pos);
            if (npc.Brain.ReactionLeft > 0f)
            {
                return;
            }

            // Wer noch verschnauft, belegt kein Recht: So kommt der Nächste dran.
            bool mayAttack = npc.Brain.AttackPauseLeft <= c.Tuning.Behavior.StrikeQueueSeconds
                && AttackDirector.TryRequest(c, npc.Id, target.Id,
                AttackRightKind.Melee, c.Tuning.Calm.BrawlerTimeoutSeconds);
            bool hasSight = LineOfSight.IsClear(c.Floor, npc.Pos, target.Pos);
            float distance = Vec2.Distance(npc.Pos, target.Pos);
            if (!mayAttack)
            {
                Wait(c, npc, target, distance, hasSight);
                return;
            }

            float startPx = (attack.RangePx + target.Radius) * c.Tuning.Enemies.MeleeReachFactor;
            if (distance > startPx || !hasSight)
            {
                Vec2 goal = hasSight ? ApproachPoint(c, npc, target, distance, attack.RangePx) : npc.Brain.LastKnownPos;
                CombatMoves.WalkTo(c, npc, goal, 1f);
            }
            else if (npc.Brain.AttackPauseLeft <= 0f)
            {
                float windup = CombatMoves.WindupOf(c, npc, AttackRightKind.Melee);
                AttackPlan next = attack.CreatePlan(npc.Id, target.Id, null, windup, lockSeconds: windup);
                if (!AttackDirector.Announce(c, next, npc.Pos, direction))
                {
                    npc.Brain.AttackPauseLeft = c.Tuning.Behavior.StrikeQueueSeconds;
                }
            }
        }

        private static void Strike(FloorContext c, Npc npc, Attack attack, AttackPlan plan)
        {
            CombatMoves.Execute(c, npc, attack, plan);
            AttackDirector.Finish(c, npc.Id);
            AttackDirector.Release(c, npc.Id);
            npc.Brain.AttackPauseLeft = CombatMoves.NextPause(c, npc);
        }

        private static Vec2 ApproachPoint(FloorContext c, Npc npc, Actor target, float distance, float reachPx)
        {
            if (npc.Brain.Stance != CombatStance.Flanker || distance <= reachPx * c.Tuning.Behavior.FlankUntilReachFactor)
            {
                return target.Pos;
            }

            Vec2 side = target.Pos + npc.Facing.Perpendicular * (npc.Brain.StrafeSign * c.Tuning.Enemies.FlankOffsetPx);
            return LineOfSight.IsClear(c.Floor, target.Pos, side) ? side : target.Pos;
        }

        private static void Wait(FloorContext c, Npc npc, Actor target, float distance, bool hasSight)
        {
            EnemyTuning tuning = c.Tuning.Enemies;
            if (distance > tuning.WaitRingOuterPx || !hasSight)
            {
                CombatMoves.WalkTo(c, npc, hasSight ? target.Pos : npc.Brain.LastKnownPos, c.Tuning.Behavior.StrikeApproachSpeedFactor);
                return;
            }

            CombatMoves.KeepSide(c, npc, tuning.StrafeMinSeconds, tuning.StrafeMaxSeconds);
            float radial = distance < tuning.WaitRingInnerPx ? -tuning.RetreatSpeedFactor : 0f;
            float circle = npc.Brain.StrafeSign * c.Tuning.Behavior.StrikeCircleSpeedFactor;
            npc.Brain.WantedVelocity = (npc.Facing * radial + npc.Facing.Perpendicular * circle)
                * npc.SpeedPxPerSecond;
        }
    }
}
