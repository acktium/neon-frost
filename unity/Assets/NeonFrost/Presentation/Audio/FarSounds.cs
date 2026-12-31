using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>
    /// Streut in ruhigen Augenblicken Klänge aus der Ferne: Hund, Nebelhorn, Kirchenglocke. Ist der Strom wieder da,
    /// klingen sie hoffnungsvoller. Nie zweimal hintereinander derselbe.
    /// </summary>
    public sealed class FarSounds
    {
        private readonly ContentDb _content;
        private readonly AudioTuning _tuning;
        private readonly Rng _rng;
        private FloorState _floor;
        private string _last = "";
        private readonly List<PendingHope> _pending = new List<PendingHope>();
        private float _left;
        private bool _isOpen;

        public FarSounds(ContentDb content, Rng rng)
        {
            _content = content;
            _tuning = content.Tuning.Audio;
            _rng = rng;
        }

        /// <summary>Hängt höchstens einen Klang an.</summary>
        /// <param name="isCalm">Falsch hält die Uhr an: Im Kampf lenkt nichts ab, und danach bleibt es erst einmal still.</param>
        /// <param name="inside">Anteil der Brüder unter einem Dach, 0 bis 1.</param>
        public void Update(FloorState floor, bool isCalm, float inside, float deltaSeconds, List<SoundRequest> target)
        {
            if (_floor != floor)
            {
                _floor = floor;
                _left = _rng.Range(_tuning.FarFirstMinSeconds, _tuning.FarFirstMaxSeconds);
                _isOpen = floor.Elevator.IsOpen;
                _pending.Clear();
            }

            Hope(floor, deltaSeconds, target);
            _left = isCalm ? _left - deltaSeconds : MathF.Max(_left, _tuning.Ambience.FarAfterFightSeconds);
            IReadOnlyList<FarSoundDef> sounds = _left <= 0f ? SoundsFor(floor) : null;
            if (sounds == null)
            {
                return;
            }

            _left = _rng.Range(_tuning.FarMinSeconds, _tuning.FarMaxSeconds);
            FarSoundDef chosen = Choose(sounds);
            if (chosen != null)
            {
                _last = chosen.Sound;
                AudioAmbienceTuning ambience = _tuning.Ambience;
                float width = ambience.FarPan * (1f - ambience.FarPanInsideLoss * inside);
                target.Add(new SoundRequest
                {
                    Sound = _content.Sounds[chosen.Sound],
                    Level = chosen.Gain * _rng.Range(ambience.FarGainMin, 1f) * (1f - ambience.FarInsideLoss * inside),
                    Pan = _rng.Range(-width, width),
                    Muffle = ambience.FarInsideMuffle * inside
                });
            }
        }

        // Der Strom kehrt zurück: Erst jubeln Leute, dann läutet eine Glocke. Einmal je Ebene, auch mitten im Kampf.
        private void Hope(FloorState floor, float deltaSeconds, List<SoundRequest> target)
        {
            if (floor.Elevator.IsOpen && !_isOpen)
            {
                _isOpen = true;
                _left = MathF.Max(_left, _tuning.Ambience.HopeCalmSeconds);
                foreach (HopeSoundDef sound in _tuning.Ambience.HopeSounds)
                {
                    _pending.Add(new PendingHope { Def = sound, Left = sound.DelaySeconds });
                }
            }

            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingHope next = _pending[i];
                next.Left -= deltaSeconds;
                _pending[i] = next;
                if (next.Left <= 0f)
                {
                    _pending.RemoveAt(i);
                    target.Add(new SoundRequest
                    {
                        Sound = _content.Sounds[next.Def.Sound], Level = next.Def.Gain, Pan = _rng.Range(-next.Def.Pan, next.Def.Pan)
                    });
                }
            }
        }

        private IReadOnlyList<FarSoundDef> SoundsFor(FloorState floor)
        {
            foreach (FarSoundSet set in _tuning.FarSounds)
            {
                if (set.District == floor.Def.District)
                {
                    return floor.Elevator.IsOpen ? set.Hope : set.Dark;
                }
            }

            return null;
        }

        private FarSoundDef Choose(IReadOnlyList<FarSoundDef> sounds)
        {
            int total = 0;
            foreach (FarSoundDef sound in sounds)
            {
                total += sound.Sound != _last ? sound.Weight : 0;
            }

            int roll = total > 0 ? _rng.RangeInt(0, total) : 0;
            foreach (FarSoundDef sound in sounds)
            {
                roll -= sound.Sound != _last ? sound.Weight : 0;
                if (sound.Sound != _last && roll < 0)
                {
                    return sound;
                }
            }

            return null;
        }

        /// <summary>Hält einen Klang des Hoffnungsmoments, der noch kommt.</summary>
        private struct PendingHope
        {
            public HopeSoundDef Def;
            public float Left;
        }
    }
}
