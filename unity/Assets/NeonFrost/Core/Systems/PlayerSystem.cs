using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Bewegt die Brüder: Zielen, Laufen mit Anlauf und Bremsweg, Rolle, Satz des Sprunghiebs, Rückstoß.
    /// Niederschlag und Ablenkung stehen in PlayerTakedown und PlayerDistraction.
    /// </summary>
    internal static class PlayerSystem
    {
        internal static void Step(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                PlayerTakedown.Step(c, player);
                if (player.IsDowned)
                {
                    continue;
                }

                PlayerAim.Step(c, player);
                player.Motion.IsSneaking = PlayerRules.Can(player, PlayerAction.Move) && player.Input.IsHeld(Buttons.Sneak);
                TryStartRoll(c, player);
                PlayerDistraction.TryThrow(c, player);
                if (player.Mode == PlayerMode.Rolling)
                {
                    StepRoll(c, player);
                }
                else if (player.Mode == PlayerMode.Leaping)
                {
                    StepLeap(c, player);
                }
                else if (PlayerRules.Can(player, PlayerAction.Move))
                {
                    Walk(c, player);
                }
                else
                {
                    player.Velocity = Vec2.Zero;
                }

                MotionService.StepKnockback(c, player);
            }
        }

        private static void TryStartRoll(FloorContext c, Player player)
        {
            PlayerTuning tuning = c.Tuning.Player;
            if (player.Input.RollBuffer <= 0f || player.Motion.RollCooldown > 0f || !PlayerRules.Can(player, PlayerAction.Roll))
            {
                return;
            }

            Vec2 move = player.Input.Command.Move;
            player.Input.RollBuffer = 0f;
            player.Motion.RollDirection = move.LengthSquared > 0f ? move.Normalized : player.Facing;
            player.Motion.RollCooldownTotal = PlayerStats.Of(c, player, Stat.RollCooldown, tuning.RollCooldownSeconds);
            player.Motion.RollCooldown = player.Motion.RollCooldownTotal;
            player.Motion.LeapWindow = tuning.LeapWindowSeconds;
            player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, tuning.RollInvulnerableSeconds);
            PlayerModes.Enter(player, PlayerMode.Rolling, tuning.RollSeconds);
            c.Emit(new SimEvent(SimEventKind.Roll, player.Id, pos: player.Pos, dir: player.Motion.RollDirection));
        }

        private static void StepRoll(FloorContext c, Player player)
        {
            PlayerTuning tuning = c.Tuning.Player;

            // Der letzte Teilschritt ist kürzer, damit Weite und Dauer nicht vom Takt abhängen.
            float seconds = MathF.Min(c.Dt, player.ModeLeft);
            float middle = tuning.RollSeconds - player.ModeLeft + seconds * 0.5f;
            float speed = MathUtil.Lerp(tuning.RollStartPxPerSecond, tuning.RollEndPxPerSecond, middle / tuning.RollSeconds);
            player.Velocity = player.Motion.RollDirection * speed;
            MotionService.Move(c, player, player.Velocity * seconds);
            player.ModeLeft -= seconds;
            if (player.ModeLeft <= 0f)
            {
                player.Velocity = player.Motion.RollDirection * (tuning.RollEndPxPerSecond * tuning.RollExitSpeedFactor);
                PlayerModes.Leave(player);
            }
        }

        /// <summary>Den Satz nach vorn trägt der Eigenimpuls aus WeaponSystem; der Bruder läuft dabei schon wieder frei.</summary>
        private static void StepLeap(FloorContext c, Player player)
        {
            Walk(c, player);
            player.ModeLeft -= c.Dt;
            if (player.ModeLeft <= 0f)
            {
                PlayerModes.Leave(player);
            }
        }

        private static void Walk(FloorContext c, Player player)
        {
            PlayerTuning tuning = c.Tuning.Player;
            Vec2 wanted = player.Input.Command.Move * PlayerStats.SpeedOf(c, player);
            bool isMoving = wanted.LengthSquared > 0f;
            bool isOnIce = c.Map.At(player.Pos).IsSlippery;
            bool isSpeedingUp = isMoving && Vec2.Dot(player.Velocity, wanted) >= 0f;
            float rate = isSpeedingUp
                ? isOnIce ? tuning.IceAccelerationPerSecond : tuning.AccelerationPerSecond
                : isOnIce ? tuning.IceBrakingPerSecond : tuning.BrakingPerSecond;
            player.Velocity += (wanted - player.Velocity) * (1f - MathF.Exp(-rate * c.Dt));
            if (!isMoving && player.Velocity.Length < c.Tuning.Player.StandStillPxPerSecond)
            {
                player.Velocity = Vec2.Zero;
            }

            Vec2 moved = MotionService.Move(c, player, player.Velocity * c.Dt);
            StepNoise(c, player, moved.Length);
        }

        private static void StepNoise(FloorContext c, Player player, float moved)
        {
            PlayerTuning tuning = c.Tuning.Player;
            player.Motion.StepDistance += moved;
            if (player.Motion.StepDistance < tuning.StepDistancePx)
            {
                return;
            }

            player.Motion.StepDistance -= tuning.StepDistancePx;
            float radius = PlayerStats.Of(c, player, Stat.StepNoise, tuning.StepNoiseRadiusPx)
                * (player.Motion.IsSneaking ? c.Tuning.Stealth.SneakStepNoiseFactor : 1f);
            NoiseService.Make(c, player.Pos, radius, player.Id, isLoud: false);
            c.Emit(new SimEvent(SimEventKind.Footstep, player.Id, pos: player.Pos, amount: radius, key: c.Map.At(player.Pos).Id));
        }
    }
}
