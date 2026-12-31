using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Wählt die Wetterschicht jeder Ansicht. Wer unter einem Dach steht, sieht keinen Niederschlag; der Wechsel ist weich.
    /// Im gemeinsamen Bild zählt der Anteil der Brüder, die draußen sind.
    /// </summary>
    internal sealed class WeatherPainter
    {
        private const float FadePerSecond = 2f;

        // Nach so viel beginnen die Phasen von vorn. Beide Zahlen sind Vielfache der Kachelmaße im Wettershader; darum springt
        // dabei keine Flocke.
        private const float FallRound = 1152f;
        private const float DriftRound = 936f;

        // Formeln der Vorlage (fx.py): Sturm beschleunigt den Fall und verstärkt den Wind.
        private const float StormFall = 1.2f;
        private const float StormWind = 1.5f;
        private const float SlantCalm = 0.3f;
        private const float SlantStorm = 0.5f;
        private const float MaxSlant = 1.3f;

        private readonly SceneSky _tuning;
        private readonly SceneSeasons _seasons;
        private readonly float[] _open = new float[2];
        private bool _snaps = true;
        private float _fall;
        private float _drift;

        public WeatherPainter(SceneSky tuning, SceneSeasons seasons)
        {
            _tuning = tuning;
            _seasons = seasons;
        }

        /// <summary>Neue Ebene: Der erste Wert gilt sofort.</summary>
        public void Clear()
        {
            _snaps = true;
        }

        public void Update(FloorState floor, float deltaSeconds)
        {
            for (int i = 0; i < floor.Players.Count; i++)
            {
                Player player = floor.Players[i];
                float wanted = floor.IsInside(player.Pos) ? 0f : 1f;
                int slot = (int)player.Brother;
                _open[slot] = _snaps ? wanted : MathUtil.Approach(_open[slot], wanted, FadePerSecond * deltaSeconds);
            }

            _snaps = false;
            WeatherState weather = floor.Weather;
            float pace = deltaSeconds * (1f + StormFall * weather.Storm);
            _fall = (_fall + pace) % FallRound;
            _drift = (_drift + pace * PushOf(weather)) % DriftRound;
        }

        public void Paint(FloorState floor, ViewPlan view)
        {
            WeatherLook look = LookOf(floor.Weather, _tuning);
            float open = OpenShare(floor, view.Brother);
            look.Strength *= open;
            look.Fog *= open;
            look.Clouds *= open;
            look.Snow *= open;
            look.Rain *= open;
            look.Storm *= open;
            look.Warmth = _seasons.Of(floor.Season).Warmth;
            look.FallPhase = _fall;
            look.DriftPhase = _drift;
            look.FirstBrother = floor.Players.Count > 0 ? floor.Players[0].Pos : view.Center;
            look.SecondBrother = floor.Players.Count > 1 ? floor.Players[1].Pos : look.FirstBrother;
            view.Weather = look;
        }

        /// <summary>
        /// Übersetzt das Wetter in Bildwerte. Niederschlag geht immer vor, damit Restschnee im Nebel nicht verschwindet;
        /// Schnee und starker Sturm zusammen sind ein Schneesturm, Regen und Sturm bleiben Regen.
        /// </summary>
        internal static WeatherLook LookOf(WeatherState weather, SceneSky tuning)
        {
            var look = new WeatherLook
            {
                Wind = new Vec2(weather.Wind, 0f), Clouds = weather.Clouds, Snow = weather.Snow, Rain = weather.Rain,
                Storm = weather.Storm, Sun = weather.Sun,
                Slant = MathUtil.Clamp(PushOf(weather) * (SlantCalm + SlantStorm * weather.Storm), -MaxSlant, MaxSlant),
                Fog = MathUtil.Lerp(weather.Fog, MathF.Max(weather.Fog, tuning.GustFog), weather.Gust)
            };
            Choose(ref look, weather.Storm >= tuning.BlizzardFromStorm ? WeatherKind.Blizzard : WeatherKind.Snow, weather.Snow);
            Choose(ref look, WeatherKind.Rain, weather.Rain);
            if (look.Kind == WeatherKind.None)
            {
                Choose(ref look, WeatherKind.Fog, look.Fog);
            }

            return look;
        }

        private static float PushOf(WeatherState weather)
        {
            return weather.Wind * (1f + StormWind * weather.Storm);
        }

        private static void Choose(ref WeatherLook look, WeatherKind kind, float strength)
        {
            if (strength > look.Strength)
            {
                look.Kind = kind;
                look.Strength = strength;
            }
        }

        /// <summary>Welcher Teil dieser Ansicht unter freiem Himmel liegt: 0 ganz drinnen, 1 ganz draußen, weich überblendet.</summary>
        public float OpenShare(FloorState floor, int brother)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < floor.Players.Count; i++)
            {
                int slot = (int)floor.Players[i].Brother;
                if (brother == ViewPlan.BothBrothers || brother == slot)
                {
                    sum += _open[slot];
                    count++;
                }
            }

            return count == 0 ? 0f : sum / count;
        }
    }
}
