using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Rechnet aus der Eingabe die Zielrichtung. Maus: genau der Punkt, keine Hilfe. Stick: Richtung mit enger Zielhilfe.
    /// Ohne Stick: Laufrichtung, sonst letzte Richtung, mit breiter Zielhilfe.
    /// </summary>
    internal static class PlayerAim
    {
        // Darunter ist kein Ausschlag gemeint, nur Rauschen.
        private const float MinInputSquared = 0.0001f;

        public static void Step(FloorContext c, Player player)
        {
            PlayerCommand command = player.Input.Command;
            int lastTargetId = player.Input.AimTargetId;
            player.Input.AimTargetId = 0;

            // Das Schwanken vom letzten Schritt erst herausnehmen, sonst drehte es den Bruder im Stand immer weiter.
            player.Facing = player.Facing.Rotate(-player.Input.AimSway);
            FindDirection(c, player, command, lastTargetId);
            player.Input.AimSway = player.Inventory.WineLeft > 0f
                ? MathF.Sin(c.Floor.Time * c.Tuning.Player.WineSwayRadiansPerSecond) * player.Inventory.WineSwayRadians
                : 0f;
            player.Facing = player.Facing.Rotate(player.Input.AimSway);
        }

        private static void FindDirection(FloorContext c, Player player, in PlayerCommand command, int lastTargetId)
        {
            if (command.AimIsPoint)
            {
                Vec2 toPoint = command.Aim - player.Pos;
                player.Input.AimPoint = command.Aim;
                player.Facing = toPoint.LengthSquared > 1f ? toPoint.Normalized : player.Facing;
                return;
            }

            PlayerTuning tuning = c.Tuning.Player;
            bool hasStick = command.Aim.LengthSquared > MinInputSquared;
            bool isMoving = command.Move.LengthSquared > MinInputSquared;
            Vec2 direction = hasStick ? command.Aim.Normalized : isMoving ? command.Move.Normalized : player.Facing;
            float degrees = hasStick ? tuning.AimAssistStickDegrees
                : isMoving ? tuning.AimAssistMoveDegrees
                : tuning.AimAssistIdleDegrees;
            Npc target = FindTarget(c, player, direction, degrees * c.Run.Options.AimAssistFactor, lastTargetId);
            player.Facing = target == null ? direction : (target.Pos - player.Pos).Normalized;
            player.Input.AimTargetId = target == null ? 0 : target.Id;
            player.Input.AimPoint = target == null ? player.Pos + direction * tuning.AimAssistRangePx : target.Pos;
        }

        /// <summary>
        /// Sucht den Gegner oder die Zielperson, die am wenigsten neben der Richtung liegt; Entfernung zählt nur wenig mit. Das
        /// bisherige Ziel bekommt etwas Vorsprung, damit die Hilfe zwischen zwei Gegnern nicht hin und her springt.
        /// </summary>
        private static Npc FindTarget(FloorContext c, Player player, Vec2 direction, float coneDegrees, int lastTargetId)
        {
            if (coneDegrees <= 0f)
            {
                return null;
            }

            PlayerTuning tuning = c.Tuning.Player;
            Npc best = null;
            float bestScore = float.MaxValue;
            foreach (Npc npc in c.Floor.NpcList)
            {
                Vec2 offset = npc.Pos - player.Pos;
                float distance = offset.Length;
                if (!npc.IsStanding || distance > tuning.AimAssistRangePx || distance <= npc.Radius
                    || !FactionRules.IsHostileToBrothers(c, npc) && !ObjectiveTargets.IsPrey(c, npc))
                {
                    continue;
                }

                float bodyAngle = MathF.Asin(npc.Radius / distance);
                float angle = MathF.Abs(MathUtil.WrapAngle(offset.Angle - direction.Angle)) - bodyAngle;
                float hold = npc.Id == lastTargetId ? tuning.AimAssistHoldDegrees : 0f;
                float degrees = MathF.Max(0f, angle) * 180f / MathUtil.Pi - hold;
                float score = degrees + distance / tuning.AimAssistPxPerDegree;
                if (degrees <= coneDegrees && score < bestScore && LineOfSight.IsClear(c.Floor, player.Pos, npc.Pos))
                {
                    best = npc;
                    bestScore = score;
                }
            }

            return best;
        }
    }
}
