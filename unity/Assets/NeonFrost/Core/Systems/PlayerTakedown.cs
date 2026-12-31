using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt den stillen Niederschlag: Schlagtaste hinter einem Ahnungslosen, geduckt oder getarnt. Menschen schlafen danach,
    /// Roboter fallen aus. Wer den Griff abbricht oder dabei getroffen wird, fliegt auf.
    /// </summary>
    internal static class PlayerTakedown
    {
        private const string TakedownSound = "melee_hit";

        /// <summary>Beginnt den Griff statt eines Schlags; falsch, wenn niemand passend dasteht.</summary>
        public static bool TryStart(FloorContext c, Player player)
        {
            bool isStealthy = player.Mode == PlayerMode.Free && (player.Motion.IsSneaking || player.Ability.IsCloaked);
            Npc victim = isStealthy ? FindVictim(c, player) : null;
            if (victim == null)
            {
                return false;
            }

            PlayerModes.Enter(player, PlayerMode.Channeling, 0f);
            player.Motion.TakedownTargetId = victim.Id;
            player.Motion.GripVictimId = victim.Id;
            player.Velocity = Vec2.Zero;
            WeaponUse.BreakCloak(c, player);
            return true;
        }

        public static void Step(FloorContext c, Player player)
        {
            if (player.Motion.GripVictimId == 0)
            {
                return;
            }

            Npc victim = c.Floor.FindNpc(player.Motion.GripVictimId);
            bool isHolding = player.Mode == PlayerMode.Channeling && player.Motion.TakedownTargetId != 0
                && player.SecondsSinceHurt >= player.ModeSeconds;
            if (!isHolding || !IsStillHeld(c, player, victim))
            {
                Release(player);
                Discover(c, player, victim);
                return;
            }

            victim.Brain.Suspicion = MathF.Min(victim.Brain.Suspicion, c.Tuning.Stealth.SuspicionInGrip);
            if (player.ModeSeconds >= c.Tuning.Stealth.TakedownSeconds)
            {
                Release(player);
                Finish(c, player, victim);
            }
        }

        private static Npc FindVictim(FloorContext c, Player player)
        {
            Npc best = null;
            float bestDistance = c.Tuning.Stealth.TakedownRangePx;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, player.Pos);
                if (distance > 0f && distance <= bestDistance && IsOffGuard(c, player, npc))
                {
                    best = npc;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static bool IsOffGuard(FloorContext c, Player player, Npc npc)
        {
            Vec2 toPlayer = (player.Pos - npc.Pos).Normalized;
            return npc.IsStanding && !npc.IsAlly && !npc.IsBoss && !npc.IsFlying && npc.Faction != Faction.Psycho
                && !npc.Status.IsDisabled && HitRules.IsUnaware(npc)
                && npc.Brain.Suspicion < c.Tuning.Stealth.TakedownMaxSuspicion
                && Vec2.Dot(npc.Facing, toPlayer) < c.Tuning.Stealth.TakedownBehindCosine
                && Vec2.Dot(player.Facing, -toPlayer) > c.Tuning.Stealth.TakedownFacingCosine
                && LineOfSight.IsClear(c.Floor, player.Pos, npc.Pos);
        }

        private static bool IsStillHeld(FloorContext c, Player player, Npc victim)
        {
            return victim != null && victim.IsStanding && !victim.Status.IsDisabled && HitRules.IsUnaware(victim)
                && Vec2.Distance(victim.Pos, player.Pos) <= c.Tuning.Stealth.TakedownRangePx * c.Tuning.Stealth.TakedownGripRangeFactor;
        }

        private static void Release(Player player)
        {
            player.Motion.TakedownTargetId = 0;
            player.Motion.GripVictimId = 0;
            if (player.Mode == PlayerMode.Channeling)
            {
                PlayerModes.Leave(player);
            }
        }

        private static void Finish(FloorContext c, Player player, Npc victim)
        {
            StealthTuning stealth = c.Tuning.Stealth;
            if (victim.Body == BodyKind.Robot)
            {
                StatusService.Start(c, victim, StatusKind.Stunned, stealth.TakedownRobotStunSeconds, player.Id, SourceSide.Brother);
            }
            else
            {
                StatusService.Start(c, victim, StatusKind.Asleep, stealth.TakedownSleepSeconds, player.Id, SourceSide.Brother);
            }

            victim.Brain.Suspicion = c.Tuning.Stealth.SuspicionAfterGrip;
            victim.Brain.SuspectId = player.Id;
            victim.Brain.LastKnownPos = player.Pos;
            player.Weapons.MeleeCooldown = MathF.Max(player.Weapons.MeleeCooldown, c.Tuning.Stealth.TakedownMeleePauseSeconds);
            c.Emit(new SimEvent(SimEventKind.Sound, player.Id, victim.Id, player.Pos, amount: c.Tuning.Audio.Events.TakedownFactor,
                key: TakedownSound));
            NoiseService.Make(c, victim.Pos, stealth.TakedownNoiseRadiusPx, player.Id);
        }

        private static void Discover(FloorContext c, Player player, Npc victim)
        {
            if (victim == null || !victim.IsStanding || victim.Status.IsDisabled)
            {
                return;
            }

            NoiseService.Make(c, victim.Pos, c.Tuning.Stealth.TakedownNoiseRadiusPx, player.Id);
            if (!HitRules.IsUnaware(victim))
            {
                return;
            }

            if (FactionRules.IsHostileToBrothers(c, victim))
            {
                CombatMoves.EnterCombat(c, victim, player);
            }
            else if (victim.Faction == Faction.Gang || victim.Faction == Faction.Corp)
            {
                BrainReactions.Provoke(c, victim, player);
            }
        }
    }
}
