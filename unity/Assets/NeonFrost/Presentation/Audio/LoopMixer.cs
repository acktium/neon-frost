using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>
    /// Stellt die Umgebungsschleifen ein: Wetter, Viertel, Innenraum und Quellen wie Feuertonnen. Drinnen klingt das
    /// Draußen leiser, im Kampf tritt alles zurück.
    /// </summary>
    public sealed class LoopMixer
    {
        private const string Wind = "amb_wind";
        private const string Rain = "amb_rain";
        private const string Storm = "amb_storm";
        private const string Fire = "amb_fire";

        private readonly AudioTuning _tuning;
        private readonly SoundSpace _space;
        private readonly List<SoundDef> _loops = new List<SoundDef>();
        private FloorState _floor;
        private readonly Dictionary<string, Vec2> _places = new Dictionary<string, Vec2>();
        private float _inside;

        public LoopMixer(ContentDb content, SoundSpace space)
        {
            _tuning = content.Tuning.Audio;
            _space = space;
            foreach (SoundDef sound in content.Sounds.All)
            {
                if (sound.IsLoop && sound.Group != "music")
                {
                    _loops.Add(sound);
                }
            }
        }

        /// <summary>Anteil der stehenden Brüder unter einem Dach, geglättet; gilt ab dem ersten Fill einer Ebene.</summary>
        public float Inside => _inside;

        /// <param name="volume">Regler des Spielers, 0 bis 1.</param>
        public void Fill(List<LoopTarget> target, FloorState floor, in CombatMood mood, float volume, float deltaSeconds)
        {
            if (_floor != floor)
            {
                _places.Clear();
            }

            UpdateInside(floor, deltaSeconds);
            AudioAmbienceTuning ambience = _tuning.Ambience;
            float rain = Math.Max(floor.Weather.Rain, ambience.StormRainShare * floor.Weather.Storm);
            bool isFight = mood.IsBossFight || mood.IsCombat;
            float duck = mood.IsBossFight ? _tuning.DuckBoss : mood.IsCombat ? _tuning.DuckCombat : 1f;
            foreach (SoundDef loop in _loops)
            {
                float pan = 0f;
                float muffle = 0f;
                float share = 0f;
                switch (loop.Group)
                {
                    case "weather":
                        share = WeatherShare(loop.Id, floor.Weather) * duck;
                        break;
                    case "bed" when loop.District == (int)floor.Def.District:
                        share = (1f - _tuning.BedInsideLoss * _inside) * Yield(duck, _tuning.DuckBedKeep)
                            * BedWeather(floor.Weather, rain) * (floor.Elevator.IsOpen ? ambience.BedHopeFactor : 1f);
                        break;
                    case "indoor":
                        share = _inside * (1f + ambience.IndoorRainGain * rain) * (isFight ? ambience.IndoorFightFactor : 1f);
                        break;
                    case "emitter":
                        share = EmitterShare(loop, floor, out pan, out muffle) * Yield(duck, _tuning.DuckEmitterKeep)
                            * (1f - ambience.EmitterRainLoss * rain);
                        Glide(loop.Id, share > 0f, deltaSeconds, ref pan, ref muffle);
                        break;
                }

                Add(target, loop, loop.Volume * share * volume, pan, muffle);
            }
        }

        /// <summary>Am Lagerfeuer knistert nur das Feuer.</summary>
        public void FillCampfire(List<LoopTarget> target, float volume)
        {
            foreach (SoundDef loop in _loops)
            {
                if (loop.Id == Fire)
                {
                    Add(target, loop, _tuning.Ambience.CampfireLevel * volume, 0f, 0f);
                }
            }
        }

        private static float Yield(float duck, float keep)
        {
            return keep + (1f - keep) * duck;
        }

        // Regen, Sturm und Schnee drängen die Stadt in den Hintergrund.
        private float BedWeather(WeatherState weather, float rain)
        {
            AudioAmbienceTuning ambience = _tuning.Ambience;
            return Math.Max(ambience.BedWeatherMin, 1f - ambience.BedRainLoss * rain - ambience.BedStormLoss * weather.Storm
                - ambience.BedWindLoss * Math.Abs(weather.Wind) - ambience.BedSnowLoss * weather.Snow - ambience.BedFogLoss * weather.Fog);
        }

        // Wechselt der nächste Bruder, wandert die Quelle hinüber, statt zu springen. Eine neue Quelle steht sofort richtig.
        private void Glide(string loop, bool isHeard, float deltaSeconds, ref float pan, ref float muffle)
        {
            if (!isHeard)
            {
                _places.Remove(loop);
                return;
            }

            if (_places.TryGetValue(loop, out Vec2 last))
            {
                float step = _tuning.Ambience.GlidePerSecond * deltaSeconds;
                pan = last.X + MathUtil.Clamp(pan - last.X, -step, step);
                muffle = last.Y + MathUtil.Clamp(muffle - last.Y, -step, step);
            }

            _places[loop] = new Vec2(pan, muffle);
        }

        /// <param name="level">Pegel der Schleife samt Regler, ohne den Faktor für alle Umgebungsschleifen.</param>
        private void Add(List<LoopTarget> target, SoundDef loop, float level, float pan, float muffle)
        {
            float gain = MathUtil.Clamp01(_tuning.AmbienceFactor * level);
            if (gain >= _tuning.MinAudibleGain)
            {
                target.Add(new LoopTarget { Sound = loop.Id, Gain = gain, Pan = pan, Muffle = muffle });
            }
        }

        // Anteil der stehenden Brüder unter einem Dach; gleitet, damit eine Tür nicht knackt.
        private void UpdateInside(FloorState floor, float deltaSeconds)
        {
            int standing = 0;
            int inside = 0;
            foreach (Player player in floor.Players)
            {
                if (!player.IsDowned || floor.Players.Count == 1)
                {
                    standing++;
                    inside += floor.IsInside(player.Pos) || !floor.Map.At(player.Pos).IsOutdoor ? 1 : 0;
                }
            }

            float wanted = standing > 0 ? inside / (float)standing : _inside;
            float step = _tuning.InsideSeconds > 0f ? deltaSeconds / _tuning.InsideSeconds : 1f;
            _inside = _floor != floor ? wanted : _inside + MathUtil.Clamp(wanted - _inside, -step, step);
            _floor = floor;
        }

        private float WeatherShare(string loop, WeatherState weather)
        {
            switch (loop)
            {
                case Wind:
                    return MathUtil.Clamp01(_tuning.WindBase + _tuning.WindPerWind * Math.Abs(weather.Wind)
                        + _tuning.WindPerSnow * weather.Snow) * (1f - _tuning.WindInsideLoss * _inside);
                case Rain: return weather.Rain * (1f - _tuning.RainInsideLoss * _inside);
                case Storm: return weather.Storm * (1f - _tuning.StormInsideLoss * _inside);
                default: return 0f;
            }
        }

        private float EmitterShare(SoundDef loop, FloorState floor, out float pan, out float muffle)
        {
            var sum = new EmitterSum();
            foreach (Prop prop in floor.Props)
            {
                if (!prop.IsDestroyed && Contains(loop.PropKinds, prop.Def.Id))
                {
                    AddEmitter(ref sum, loop, floor, prop.Pos, 0f);
                }
            }

            if (loop.Id == Fire)
            {
                foreach (Zone zone in floor.Zones)
                {
                    if (!zone.Removed && zone.Effect == ZoneEffect.Fire)
                    {
                        AddEmitter(ref sum, loop, floor, zone.Pos, zone.Radius * _tuning.Ambience.FireZoneReach);
                    }
                }
            }

            pan = sum.Power > 0f ? sum.Pan / sum.Power : 0f;
            muffle = sum.Power > 0f ? sum.Muffle / sum.Power : 0f;
            return Math.Min(_tuning.EmitterSumMax, MathF.Sqrt(sum.Power));
        }

        private static bool Contains(IReadOnlyList<string> kinds, string kind)
        {
            for (int i = 0; i < kinds.Count; i++)
            {
                if (kinds[i] == kind)
                {
                    return true;
                }
            }

            return false;
        }

        private void AddEmitter(ref EmitterSum sum, SoundDef loop, FloorState floor, Vec2 pos, float reachPx)
        {
            Player listener = SoundSpace.ListenerFor(floor, pos);
            float distance = listener == null ? 0f : Math.Max(0f, Vec2.Distance(listener.Pos, pos) - reachPx);
            if (listener == null || distance >= loop.RadiusPx)
            {
                return;
            }

            Vec2 way = pos - listener.Pos;
            float share = MathF.Pow(1f - distance / loop.RadiusPx, _tuning.EmitterPower);
            float muffle = _space.MuffleBetween(floor, listener.Pos, pos);

            // Hinter Wänden bleibt vom Summen nur der dumpfe Rest.
            share *= 1f - muffle * 0.5f;
            float power = share * share;
            float side = MathUtil.Clamp(way.X / _tuning.EmitterPanPx, -_tuning.PanMax, _tuning.PanMax);
            sum.Power += power;
            sum.Pan += power * side / (1f + Math.Abs(way.Y) / _tuning.PanDepthPx);
            sum.Muffle += power * muffle;
        }

        /// <summary>Sammelt mehrere Quellen derselben Schleife zu einer.</summary>
        private struct EmitterSum
        {
            public float Power;
            public float Pan;
            public float Muffle;
        }
    }
}
