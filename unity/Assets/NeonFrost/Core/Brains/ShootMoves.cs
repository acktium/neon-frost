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
    /// Führt den Fernkampf: Abstand halten, um ein Recht bitten, sichtbar zielen, schießen. Kurz vor dem Schuss rastet die
    /// Richtung ein; wer dann zur Seite geht, wird nicht getroffen. Wer ein Recht hat, kreist nicht.
    /// </summary>
    internal static class ShootMoves
    {
        public static void Step(FloorContext c, Npc npc, Attack attack, Actor target, int shots, float gapSeconds)
        {
            if (npc.Brain.Plan != null)
            {
                Follow(c, npc, target, attack, gapSeconds);
                return;
            }

            Vec2 direction = CombatMoves.Face(npc, target.Pos);
            if (npc.Brain.ReactionLeft > 0f)
            {
                return;
            }

            bool hasSight = LineOfSight.IsClear(c.Floor, npc.Pos, target.Pos);
            float distance = Vec2.Distance(npc.Pos, target.Pos);
            if (hasSight && npc.Brain.AttackPauseLeft <= 0f && distance <= npc.Enemy.Attack.Shot.ProjectileRangePx)
            {
                TryAnnounce(c, npc, target, attack, direction, (shots - 1) * gapSeconds, shots);
            }

            if (npc.Brain.Plan == null)
            {
                KeepDistance(c, npc, target, distance, hasSight);
            }
        }

        private static void TryAnnounce(FloorContext c, Npc npc, Actor target, Attack attack, Vec2 direction, float salvoSeconds,
            int shots)
        {
            float windup = CombatMoves.WindupOf(c, npc, AttackRightKind.Ranged);
            float seconds = windup + salvoSeconds + c.Tuning.Calm.RightPauseSeconds;
            AttackPlan plan = attack.CreatePlan(npc.Id, target.Id, npc.Enemy.Attack.Shot, windup, c.Tuning.Enemies.AimLockSeconds);
            if (AttackDirector.TryRequest(c, npc.Id, target.Id, AttackRightKind.Ranged, seconds)
                && AttackDirector.Announce(c, plan, Muzzle.Find(c, npc.Pos, direction), direction))
            {
                npc.Brain.ShotsLeft = shots;
                npc.Brain.ShotGapLeft = 0f;
                return;
            }

            npc.Brain.AttackPauseLeft = c.Ai.Range(c.Tuning.Behavior.ShootRetryMinSeconds, c.Tuning.Behavior.ShootRetryMaxSeconds);
        }

        private static void Follow(FloorContext c, Npc npc, Actor target, Attack attack, float gapSeconds)
        {
            NpcBrainState brain = npc.Brain;
            AttackPlan plan = brain.Plan;
            if (!plan.IsLocked)
            {
                Vec2 direction = CombatMoves.Face(npc, target.Pos);
                AttackDirector.Aim(plan, Muzzle.Find(c, npc.Pos, direction), direction);
            }

            if (!plan.IsDue)
            {
                return;
            }

            brain.ShotGapLeft -= c.Dt;
            if (brain.ShotGapLeft > 0f)
            {
                return;
            }

            CombatMoves.Execute(c, npc, attack, plan);
            brain.ShotsLeft--;
            brain.ShotGapLeft = gapSeconds;
            if (brain.ShotsLeft <= 0)
            {
                AttackDirector.Finish(c, npc.Id);
                brain.AttackPauseLeft = CombatMoves.NextPause(c, npc);
            }
        }

        private static void KeepDistance(FloorContext c, Npc npc, Actor target, float distance, bool hasSight)
        {
            EnemyTuning tuning = c.Tuning.Enemies;
            CombatStance stance = npc.Brain.Stance;
            float preferred = stance == CombatStance.Close ? tuning.CloseDistancePx
                : stance == CombatStance.Flanker ? tuning.FlankerDistancePx : tuning.AnchorDistancePx;
            if (!hasSight || distance > preferred * tuning.ApproachDistanceFactor)
            {
                CombatMoves.WalkTo(c, npc, hasSight ? target.Pos : npc.Brain.LastKnownPos, 1f);
                return;
            }

            float radial = distance < preferred * tuning.RetreatDistanceFactor ? -tuning.RetreatSpeedFactor
                : distance > preferred ? c.Tuning.Behavior.ShootApproachSpeedFactor : 0f;
            float lateral = 0f;
            if (!AttackDirector.HasRight(c.Floor, npc.Id))
            {
                CombatMoves.KeepSide(c, npc, tuning.StrafeMinSeconds, tuning.StrafeMaxSeconds);
                lateral = npc.Brain.StrafeSign
                    * (stance == CombatStance.Flanker ? tuning.FlankerStrafeFactor : tuning.AnchorStrafeFactor);
            }

            npc.Brain.WantedVelocity = (npc.Facing * radial + npc.Facing.Perpendicular * lateral) * npc.SpeedPxPerSecond;
        }
    }
}
