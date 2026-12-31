using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Führt eine Überwachungskamera: Sie braucht Zeit, bis sie sicher ist, zeigt sie an (State.Detection) und ruft dann Alarm.
    /// Verdächtig ist nur, wer in einem gesperrten Raum steht oder gesucht wird.
    /// </summary>
    internal static class CameraControl
    {
        private const float HalfSuspicion = 0.5f;

        public static void Step(FloorContext c, Prop camera)
        {
            PropState state = camera.State;
            SecurityCameraDef def = camera.Def.Camera;
            Player seen = state.OffLeft > 0f || state.AllyLeft > 0f ? null : FindSuspect(c, camera);
            if (seen == null)
            {
                state.TargetId = 0;
                state.Detection = MathF.Max(0f, state.Detection - c.Dt * HalfSuspicion / def.ForgetSeconds);
                return;
            }

            state.TargetId = seen.Id;
            state.AimRadians = (seen.Pos - camera.Body.Center).Angle;
            float seconds = def.DetectSeconds * LampService.DetectFactor(c, seen)
                * (seen.Motion.IsSneaking ? c.Tuning.Stealth.SneakDetectFactor : 1f);
            state.Detection = MathUtil.Clamp01(state.Detection + c.Dt / seconds);
            if (state.Detection >= 1f)
            {
                AlarmService.Raise(c, seen.Pos, camera.Id, ReasonFor(c, seen));
            }
        }

        /// <summary>Was die Kamera an diesem Bruder stört. Der Sperrbereich zählt zuerst: Den kann er verlassen.</summary>
        public static string ReasonFor(FloorContext c, Player player)
        {
            return DeviceSight.IsTrespassing(c.Floor, player) ? AlarmReasons.Trespassing : AlarmReasons.Wanted;
        }

        private static Player FindSuspect(FloorContext c, Prop camera)
        {
            Player nearest = null;
            float best = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                float distance = Vec2.Distance(camera.Body.Center, player.Pos);
                if (distance < best && (c.Run.Wanted.Stars > 0 || DeviceSight.IsTrespassing(c.Floor, player))
                    && DeviceSight.Sees(c, camera, player, camera.Def.Camera.RangePx))
                {
                    nearest = player;
                    best = distance;
                }
            }

            return nearest;
        }
    }
}
