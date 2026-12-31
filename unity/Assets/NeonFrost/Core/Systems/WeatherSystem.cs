using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt das Wetter: weiche Übergänge und Böen im Schneesturm; Blitze stehen in WeatherLightning. Die Werte in WeatherState
    /// lesen Regeln und Bild gleichermaßen. Überdachte Ebenen haben kein Wetter.
    /// </summary>
    internal static class WeatherSystem
    {
        internal static void Step(FloorContext c)
        {
            if (!c.Floor.Level.IsOutdoor)
            {
                return;
            }

            WeatherState weather = c.Floor.Weather;
            if (!weather.IsStarted)
            {
                Start(c, weather);
            }

            // Sind alle unter dem Dach, steht die Wetteruhr: Draußen verpassen sie nichts.
            bool isEveryoneRoofed = IsEveryoneRoofed(c.Floor);
            weather.Left -= isEveryoneRoofed ? 0f : c.Dt;
            if (weather.Left <= 0f)
            {
                ChangeTo(c, weather, ChooseNext(c, weather));
            }

            Blend(c, weather);
            Shelter(c, weather, isEveryoneRoofed);
            StepGust(c, weather);
            WeatherLightning.Step(c, weather);
            SkyFlashes.Step(c, weather);
        }

        /// <summary>Beginnt ein anderes Wetter; es blendet weich ein.</summary>
        internal static void ChangeTo(FloorContext c, WeatherState weather, string next)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            weather.CalmChanges = IsIntense(tuning, tuning.States[weather.Current]) ? 0 : weather.CalmChanges + 1;
            weather.Previous = weather.Current;
            weather.Current = next;
            weather.Blend = 0f;
            weather.Left = DurationOf(c, tuning.States[next]);
            c.Emit(new SimEvent(SimEventKind.WeatherChanged, amount: tuning.BlendSeconds, key: next));
        }

        /// <summary>Heftig sind Gewitter und Schneesturm.</summary>
        internal static bool IsIntense(WeatherTuning tuning, WeatherStateDef state)
        {
            return state.Storm >= tuning.IntenseStormFrom;
        }

        /// <summary>So viel Tempo lässt ein Schneesturm einer Figur an diesem Ort; unter dem Dach immer 1.</summary>
        internal static float SpeedFactor(WeatherTuning tuning, FloorState floor, Vec2 pos)
        {
            WeatherState weather = floor.Weather;
            return floor.IsRoofed(pos) ? 1f : 1f - tuning.SnowSlowdown * MathF.Min(weather.Snow, weather.Storm);
        }

        /// <summary>So weit trägt Lärm von diesem Ort: Regen, Sturm und Böen übertönen ihn, unter dem Dach nicht.</summary>
        internal static float NoiseFactor(WeatherTuning tuning, FloorState floor, Vec2 source)
        {
            WeatherState weather = floor.Weather;
            return floor.IsRoofed(source) ? 1f : (1f - tuning.RainNoiseLoss * weather.Rain - tuning.StormNoiseLoss * weather.Storm)
                * MathUtil.Lerp(1f, tuning.GustNoiseFactor, weather.Gust);
        }

        /// <summary>Stehen alle Brüder unter dem Dach des Turms?</summary>
        internal static bool IsEveryoneRoofed(FloorState floor)
        {
            foreach (Player player in floor.PlayerList)
            {
                if (!floor.IsRoofed(player.Pos))
                {
                    return false;
                }
            }

            return true;
        }

        // Unter dem Dach klingt das Wetter für Bild, Licht und Ton aus und kommt vor der Tür wieder.
        private static void Shelter(FloorContext c, WeatherState weather, bool isEveryoneRoofed)
        {
            weather.Shelter = MathUtil.Approach(weather.Shelter, isEveryoneRoofed ? 1f : 0f, c.Dt / c.Tuning.Weather.RoofBlendSeconds);
            float open = 1f - weather.Shelter;
            weather.Snow *= open;
            weather.Rain *= open;
            weather.Storm *= open;
            weather.Fog *= open;
            weather.Clouds *= open;
            weather.Sun *= open;
            weather.Wind *= open;
            weather.Leaves *= open;
            weather.LightFactor = MathUtil.Lerp(1f, weather.LightFactor, open);
        }

        private static void Start(FloorContext c, WeatherState weather)
        {
            weather.IsStarted = true;

            // Heftiges Wetter darf früh kommen, nur nicht zweimal kurz nacheinander.
            weather.CalmChanges = c.Tuning.Weather.CalmChangesBetween;
            weather.Left = DurationOf(c, c.Tuning.Weather.States[weather.Current]);
            weather.LightningGapLeft = c.Tuning.Weather.LightningGapMinSeconds;
        }

        private static float DurationOf(FloorContext c, WeatherStateDef state)
        {
            return c.World.Range(state.MinSeconds, state.MaxSeconds);
        }

        private static string ChooseNext(FloorContext c, WeatherState weather)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            IReadOnlyList<string> choice = tuning.States[weather.Current].Next;
            if (weather.CalmChanges >= tuning.CalmChangesBetween)
            {
                return c.World.Pick(choice);
            }

            var calm = new List<string>();
            foreach (string id in choice)
            {
                if (!IsIntense(tuning, tuning.States[id]))
                {
                    calm.Add(id);
                }
            }

            return calm.Count > 0 ? c.World.Pick(calm) : tuning.StartOf(c.Floor.Season);
        }

        private static void Blend(FloorContext c, WeatherState weather)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            WeatherStateDef to = tuning.States[weather.Current];
            WeatherStateDef from = weather.Previous.Length > 0 ? tuning.States[weather.Previous] : to;
            weather.Blend = MathUtil.Clamp01(weather.Blend + c.Dt / tuning.BlendSeconds);
            float t = weather.Blend;
            weather.Snow = MathUtil.Lerp(from.Snow, to.Snow, t);
            weather.Rain = MathUtil.Lerp(from.Rain, to.Rain, t);
            weather.Storm = MathUtil.Lerp(from.Storm, to.Storm, t);
            weather.Fog = MathUtil.Lerp(from.Fog, to.Fog, t);
            weather.Clouds = MathUtil.Lerp(from.Clouds, to.Clouds, t);
            weather.Sun = MathUtil.Lerp(from.Sun, to.Sun, t);
            weather.Wind = MathUtil.Lerp(from.Wind, to.Wind, t);
            weather.Leaves = MathUtil.Lerp(from.Leaves, to.Leaves, t);
            weather.LightFactor = MathUtil.Lerp(from.LightFactor, to.LightFactor, t);
            if (t >= 1f)
            {
                weather.Previous = "";
            }
        }

        // Eine Böe schwillt an und ab; GustStrength ist ihr einziger Regler.
        private static void StepGust(FloorContext c, WeatherState weather)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            bool isBlizzard = weather.Storm >= tuning.IntenseStormFrom && weather.Snow > weather.Rain;
            if (!isBlizzard)
            {
                weather.IsGusting = false;
                weather.GustLeft = tuning.GustPauseMinSeconds;
                weather.Gust = MathF.Max(0f, weather.Gust - c.Dt / MathF.Max(c.Dt, tuning.GustFadeSeconds));
                return;
            }

            weather.GustLeft -= c.Dt;
            if (weather.GustLeft <= 0f)
            {
                weather.IsGusting = !weather.IsGusting;
                weather.GustLeft = weather.IsGusting
                    ? tuning.GustSeconds
                    : c.World.Range(tuning.GustPauseMinSeconds, tuning.GustPauseMaxSeconds);
            }

            weather.Gust = weather.IsGusting ? tuning.GustStrength * EnvelopeOf(tuning, weather.GustLeft) : 0f;
        }

        private static float EnvelopeOf(WeatherTuning tuning, float left)
        {
            if (tuning.GustFadeSeconds <= 0f)
            {
                return 1f;
            }

            float edge = MathF.Min(left, tuning.GustSeconds - left);
            return MathUtil.Clamp01(edge / tuning.GustFadeSeconds);
        }
    }
}
