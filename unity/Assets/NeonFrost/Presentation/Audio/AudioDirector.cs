using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>
    /// Übersetzt Ereignisse und Zustand eines Bildes in den AudioPlan: was beginnt, wie laut, von wo, wie dumpf, welche
    /// Schleifen laufen und welches Stück.
    /// </summary>
    public sealed class AudioDirector
    {
        // Eigener Zufall des Tons: Er darf den Kern nie beeinflussen.
        private const ulong Seed = 0x5E11;

        private readonly ContentDb _content;
        private readonly AudioTuning _tuning;
        private readonly Rng _rng = new Rng(Seed);
        private readonly EventSounds _eventSounds;
        private readonly SoundSpace _space;
        private readonly VoicePool _voices;
        private readonly LoopMixer _loops;
        private readonly FarSounds _far;
        private readonly StateSounds _states;
        private readonly MusicDirector _music;
        private readonly List<SoundRequest> _requests = new List<SoundRequest>(64);
        private float _sinceImpact = float.MaxValue;
        private FloorState _moodFloor;
        private float _combatLeft;

        public AudioDirector(ContentDb content)
        {
            _content = content;
            _tuning = content.Tuning.Audio;
            _eventSounds = new EventSounds(content);
            _space = new SoundSpace(_tuning);
            _voices = new VoicePool(_tuning);
            _loops = new LoopMixer(content, _space);
            _far = new FarSounds(content, _rng.Fork(1UL));
            _music = new MusicDirector(content);
            _states = new StateSounds(content, _rng.Fork(2UL));
        }

        /// <summary>Füllt den geleerten Plan für ein Bild.</summary>
        public void Fill(AudioPlan plan, in AudioInput input, AppSettings settings)
        {
            float master = settings.Value("volume_master");
            float effects = master * settings.Value("volume_sfx");
            FloorState floor = input.Floor != null && input.Floor.Players.Count > 0 ? input.Floor : null;
            CombatMood mood = floor != null && input.Scene == AudioScene.Floor
                ? MoodOf(floor, input.IsPaused ? 0f : input.DeltaSeconds)
                : default;
            _voices.Advance(input.DeltaSeconds);
            _eventSounds.Advance(input.DeltaSeconds);
            _sinceImpact = Math.Min(float.MaxValue, _sinceImpact + input.DeltaSeconds);
            _requests.Clear();
            foreach (string sound in input.UiSounds)
            {
                SoundDef def = _content.Sounds[sound];
                _requests.Add(new SoundRequest { Sound = def, Level = def.Volume, IsMandatory = def.IsMandatory });
            }

            if (floor != null && input.Scene == AudioScene.Floor)
            {
                _loops.Fill(plan.Loops, floor, mood, effects, input.DeltaSeconds);
            }
            else if (input.Scene == AudioScene.Campfire)
            {
                _loops.FillCampfire(plan.Loops, effects);
            }

            if (floor != null)
            {
                CollectFloor(input, floor, mood);
            }

            foreach (SoundRequest request in _requests)
            {
                Play(plan, floor, request, effects);
            }

            plan.Music = _music.Choose(input.Scene, input.Ending, floor, mood, master * settings.Value("volume_music"), input.DeltaSeconds);
        }

        private void CollectFloor(in AudioInput input, FloorState floor, in CombatMood mood)
        {
            foreach (SimEvent simEvent in input.Events)
            {
                if (simEvent.Kind == SimEventKind.Impact)
                {
                    // Schrot trifft mit vielen Kugeln zugleich; zu hören ist ein Einschlag.
                    // Ohne Kachel oder Ding endete die Kugel in der Luft.
                    if (_sinceImpact < _tuning.ImpactGapSeconds || simEvent.Key.Length == 0)
                    {
                        continue;
                    }

                    _sinceImpact = 0f;
                }

                _eventSounds.Collect(simEvent, floor, _requests);
            }

            if (input.Scene != AudioScene.Floor || input.IsPaused)
            {
                return;
            }

            _states.Collect(floor, _requests);
            bool isCalm = !mood.IsBossFight && !mood.IsCombat && !floor.Alarm.IsActive;
            _far.Update(floor, isCalm, _loops.Inside, input.DeltaSeconds, _requests);
        }

        // Kurz nach dem letzten Angreifer ist der Kampf noch nicht vorbei: So pumpt die Musik nicht zwischen zwei Gegnern.
        private CombatMood MoodOf(FloorState floor, float deltaSeconds)
        {
            CombatMood mood = CombatMood.Of(floor);
            _combatLeft = _moodFloor != floor ? 0f : Math.Max(0f, _combatLeft - deltaSeconds);
            _moodFloor = floor;
            _combatLeft = mood.IsCombat ? _tuning.Events.CombatLingerSeconds : _combatLeft;
            mood.IsCombat |= _combatLeft > 0f;
            return mood;
        }

        private void Play(AudioPlan plan, FloorState floor, in SoundRequest request, float volume)
        {
            HeardSound heard = _space.Hear(floor, request);
            float gain = MathUtil.Clamp01(heard.Gain * _tuning.EffectFactor * volume);
            bool isAudible = request.IsMandatory ? gain > 0f : gain >= _tuning.MinAudibleGain;
            if (!isAudible)
            {
                return;
            }

            gain *= _voices.DampingFor(request.Sound);
            if (!_voices.TryStart(request, gain))
            {
                return;
            }

            int files = request.Sound.Files.Count;
            plan.Sounds.Add(new SoundPlay
            {
                Sound = request.Sound.Id, File = files > 1 ? _rng.RangeInt(0, files) : 0, Gain = gain, Pan = heard.Pan, Pitch = 1f,
                Muffle = heard.Muffle
            });
        }
    }
}
