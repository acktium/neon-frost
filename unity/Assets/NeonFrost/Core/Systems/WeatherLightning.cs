using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt Blitze im Gewitter: immer nur einer, immer mit Warnring am Boden, immer im Freien und nie auf einer Boss-Ebene.
    /// Wer den Ring verlässt, bekommt nichts ab; Gegner darin schon.
    /// </summary>
    internal static class WeatherLightning
    {
        // So oft wird ein Platz im Freien gesucht; sonst fällt der Blitz aus.
        private const int Attempts = 8;

        internal static void Step(FloorContext c, WeatherState weather)
        {
            if (weather.LightningLeft > 0f)
            {
                weather.LightningLeft -= c.Dt;
                if (weather.LightningLeft <= 0f)
                {
                    weather.LightningLeft = 0f;
                    Strike(c, weather.LightningPos);
                }

                return;
            }

            WeatherTuning tuning = c.Tuning.Weather;
            if (weather.Storm < tuning.IntenseStormFrom || weather.Rain <= weather.Snow || !WorldGate.AllowsStreetLife(c))
            {
                return;
            }

            weather.LightningGapLeft -= c.Dt;
            if (weather.LightningGapLeft <= 0f)
            {
                weather.LightningGapLeft = c.World.Range(tuning.LightningGapMinSeconds, tuning.LightningGapMaxSeconds);
                Announce(c, weather);
            }
        }

        private static void Announce(FloorContext c, WeatherState weather)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            Player brother = c.World.Pick(c.Floor.PlayerList);
            if (!IsOpenSky(c.Floor, brother.Pos))
            {
                // Wer drinnen steht, zieht keinen Blitz vor die Tür.
                return;
            }

            // Im Kampf hält der Ring Abstand: Es soll immer nur eine Gefahr zugleich zu lesen sein (W-10).
            bool isCalm = WorldEventSystem.IsCalm(c);
            float min = isCalm ? tuning.LightningMinDistancePx : tuning.LightningFightMinDistancePx;
            float max = isCalm ? tuning.LightningMaxDistancePx : tuning.LightningFightMaxDistancePx;
            Vec2 ahead = brother.Pos + brother.Velocity * tuning.LightningLeadSeconds;
            for (int i = 0; i < Attempts; i++)
            {
                Vec2 pos = ahead + Vec2.FromAngle(c.World.Range(0f, MathUtil.TwoPi)) * c.World.Range(min, max);
                if (IsOpenSky(c.Floor, pos))
                {
                    weather.LightningPos = pos;
                    weather.LightningLeft = tuning.LightningWarningSeconds;
                    c.Emit(new SimEvent(SimEventKind.Lightning, pos: weather.LightningPos, amount: tuning.LightningWarningSeconds,
                        amount2: tuning.LightningRadiusPx));
                    return;
                }
            }
        }

        private static void Strike(FloorContext c, Vec2 pos)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            c.Emit(new SimEvent(SimEventKind.Lightning, pos: pos, amount2: tuning.LightningRadiusPx));
            foreach (Player player in c.Floor.PlayerList)
            {
                Hurt(c, player, pos, tuning.LightningPlayerStunSeconds);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                Hurt(c, npc, pos, tuning.LightningStunSeconds);
            }
        }

        private static void Hurt(FloorContext c, Actor target, Vec2 pos, float stunSeconds)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            if (!target.IsStanding || Vec2.Distance(target.Pos, pos) > tuning.LightningRadiusPx || !IsOpenSky(c.Floor, target.Pos))
            {
                return;
            }

            HitResult result = DamageService.Apply(c, target, new HitRequest
            {
                Side = SourceSide.World,
                Damage = tuning.LightningDamage + tuning.LightningDamagePerFloor * c.Floor.Number,
                Type = DamageType.Shock,
                Pos = pos
            });
            if (result.IsApplied)
            {
                StatusService.Start(c, target, StatusKind.Stunned, stunSeconds, 0, SourceSide.World);
            }
        }

        /// <summary>Liegt der Ort auf der Karte, im Freien und nicht in einer Wand?</summary>
        internal static bool IsOpenSky(FloorState floor, Vec2 pos)
        {
            int x = floor.Map.ToTile(pos.X);
            int y = floor.Map.ToTile(pos.Y);
            return floor.Map.Contains(x, y) && !floor.Map.IsSolid(x, y) && !floor.IsInside(pos);
        }
    }
}
