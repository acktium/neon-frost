using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>Rechnet die Sicht: Sichtkegel, Sichtweite bei Schleichen, Tarnung und Wetter, Zeit bis zum Entdecken.</summary>
    internal static class PerceptionSight
    {
        /// <summary>Ist dieses Ziel gerade zu sehen? Nur Lesefunktion.</summary>
        public static bool CanSee(FloorContext c, Npc npc, Actor target)
        {
            if (target is Player hidden && hidden.IsHidden)
            {
                return false;
            }

            StealthTuning stealth = c.Tuning.Stealth;
            Vec2 offset = target.Pos - npc.Pos;
            float distance = offset.Length;
            if (distance > SightOf(c, npc, target))
            {
                return false;
            }

            float halfAngle = HalfAngleOf(stealth, npc);
            float close = stealth.CloseSightPx * (IsSneaking(target) ? stealth.SneakCloseSightFactor : 1f);
            bool isInCone = distance <= close || MathF.Abs(MathUtil.WrapAngle(offset.Angle - npc.Facing.Angle)) <= halfAngle;
            return isInCone && LineOfSight.IsClear(c.Floor, npc.Pos, target.Pos)
                && !(target is Player player && PropCover.Hides(c, npc.Pos, player));
        }

        /// <summary>Sekunden, die dieser Bruder zu sehen sein muss, bis die Figur ihn sicher erkennt.</summary>
        public static float DetectSeconds(FloorContext c, Npc npc, Player seen)
        {
            StealthTuning stealth = c.Tuning.Stealth;
            Vec2 offset = seen.Pos - npc.Pos;
            float distance = MathUtil.Clamp01(offset.Length / npc.SightPx);
            float edge = MathUtil.Clamp01(MathF.Abs(MathUtil.WrapAngle(offset.Angle - npc.Facing.Angle))
                / HalfAngleOf(stealth, npc));
            return MathUtil.Lerp(stealth.DetectNearSeconds, stealth.DetectFarSeconds, distance)
                * MathUtil.Lerp(1f, stealth.DetectEdgeFactor, edge)
                * (IsAlarmed(npc) ? stealth.DetectAlertFactor : 1f)
                * (npc.Origin.Role == SpawnRole.Psycho ? c.Tuning.Psycho.DetectFactor : 1f)
                * (seen.Motion.IsSneaking ? stealth.SneakDetectFactor : 1f)
                * LampService.DetectFactor(c, seen) * PropCover.DetectFactor(c, npc.Pos, seen);
        }

        /// <summary>Liegt dieser Ort in ihrem Sichtkegel? Entfernung und Wände zählen hier nicht.</summary>
        public static bool IsFacing(FloorContext c, Npc npc, Vec2 pos)
        {
            Vec2 offset = pos - npc.Pos;
            return offset.LengthSquared <= 0f
                || MathF.Abs(MathUtil.WrapAngle(offset.Angle - npc.Facing.Angle)) <= HalfAngleOf(c.Tuning.Stealth, npc);
        }

        public static Player FindNearestVisible(FloorContext c, Npc npc)
        {
            Player best = null;
            float bestDistance = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                float distance = Vec2.Distance(player.Pos, npc.Pos);
                if (player.IsStanding && !player.IsDowned && distance < bestDistance && FactionRules.IsTarget(c, npc, player)
                    && CanSee(c, npc, player))
                {
                    best = player;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>Wachsam sieht weiter herum: nach Alarm, gereizt, beim Suchen, im Kampf und jeder Cyberpsycho.</summary>
        private static bool IsWatchful(Npc npc)
        {
            return IsAlarmed(npc) || npc.Origin.Role == SpawnRole.Psycho;
        }

        /// <summary>Rechnet mit jemandem und erkennt darum schneller.</summary>
        private static bool IsAlarmed(Npc npc)
        {
            return npc.Brain.IsAlerted || npc.Brain.IsProvoked || npc.Brain.Mood != NpcMood.Calm;
        }

        private static float HalfAngleOf(StealthTuning stealth, Npc npc)
        {
            return (IsWatchful(npc) ? stealth.AlertSightHalfAngleDegrees : stealth.SightHalfAngleDegrees) * MathUtil.DegreesToRadians;
        }

        private static bool IsSneaking(Actor target)
        {
            return target is Player player && player.Motion.IsSneaking;
        }

        private static float SightOf(FloorContext c, Npc npc, Actor target)
        {
            float sight = npc.SightPx * WeatherFactor(c, npc.Pos);
            if (!(target is Player player))
            {
                return sight;
            }

            if (player.Ability.IsCloaked)
            {
                return c.Tuning.Stealth.CloakedSightPx;
            }

            return sight * LampService.SightFactor(c, player) * (player.Motion.IsSneaking ? c.Tuning.Stealth.SneakSightFactor : 1f);
        }

        /// <summary>Sturm, Regen, Nebel und Böen verkürzen die Sicht im Freien, eine klare Nacht
        /// verlängert sie; drinnen gilt das Wetter nicht.</summary>
        private static float WeatherFactor(FloorContext c, Vec2 pos)
        {
            if (c.Floor.IsInside(pos))
            {
                return 1f;
            }

            WeatherState weather = c.Floor.Weather;
            WeatherTuning tuning = c.Tuning.Weather;
            float gain = tuning.States.Contains(weather.Current)
                ? tuning.States[weather.Current].SightGain * weather.Blend
                : 0f;
            return (1f + gain) * (1f - tuning.StormSightLoss * weather.Storm) * (1f - tuning.RainSightLoss * weather.Rain)
                * (1f - tuning.FogSightLoss * weather.Fog) * MathUtil.Lerp(1f, tuning.GustSightFactor, weather.Gust);
        }
    }
}
