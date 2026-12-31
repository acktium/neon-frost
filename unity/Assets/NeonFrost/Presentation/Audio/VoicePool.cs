using System;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>
    /// Entscheidet, ob ein einmaliger Klang beginnen darf: Wiederholsperre je Klang und Ort, Höchstzahl gleichzeitiger
    /// Stimmen, Vorrang. Pflichtklänge beginnen immer und werden nie verdrängt. Klingt schon viel, beginnt Neues leiser,
    /// damit die Summe nicht übersteuert.
    /// </summary>
    public sealed class VoicePool
    {
        // So viele letzte Klänge genügen: Die Sperren dauern Hundertstelsekunden.
        private const int RecentCount = 64;

        // Summen-Begrenzer der Vorlage (audio.py): Last aus den Quadraten der abklingenden Pegel.
        private const float QuietLoad = 0.04f;
        private const float LoadWeight = 1.2f;
        private const float MinDamping = 0.5f;
        private const float FadeShare = 0.35f;
        private const float MinFadeSeconds = 0.08f;

        // Ab diesem Vorrang (Explosion, Alarm, Boss) wird nur halb so stark gedämpft.
        private const int ImportantPriority = 8;

        private readonly AudioTuning _tuning;
        private readonly Voice[] _voices;
        private readonly Recent[] _recent = new Recent[RecentCount];
        private float _time;
        private int _nextRecent;

        public VoicePool(AudioTuning tuning)
        {
            _tuning = tuning;
            _voices = new Voice[tuning.MaxVoices];
        }

        /// <summary>Belegte Stimmen; Pflichtklänge über der Höchstzahl zählen nicht mit.</summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _voices.Length; i++)
                {
                    count += _voices[i].EndsAt > _time ? 1 : 0;
                }

                return count;
            }
        }

        public void Advance(float deltaSeconds)
        {
            _time += deltaSeconds;
        }

        /// <summary>Faktor auf den Pegel eines Klangs, der jetzt beginnt; 1, solange wenig klingt.</summary>
        public float DampingFor(SoundDef sound)
        {
            float load = 0f;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].EndsAt > _time)
                {
                    float fade = MathF.Max(MinFadeSeconds, (_voices[i].EndsAt - _voices[i].StartedAt) * FadeShare);
                    float level = _voices[i].Gain * MathF.Exp(-(_time - _voices[i].StartedAt) / fade);
                    load += level * level;
                }
            }

            float damping = load <= QuietLoad ? 1f : MathF.Max(MinDamping, 1f / MathF.Sqrt(1f + LoadWeight * load));
            return sound.Priority >= ImportantPriority ? MathF.Sqrt(damping) : damping;
        }

        /// <summary>Belegt eine Stimme. Falsch: Der Klang entfällt, weil er zu früh kommt oder alle anderen wichtiger sind.</summary>
        /// <param name="gain">Pegel, mit dem er klingen wird; er zählt für DampingFor.</param>
        public bool TryStart(in SoundRequest request, float gain = 1f)
        {
            SoundDef sound = request.Sound;
            int cellX = request.IsPlaced ? (int)MathF.Floor(request.Pos.X / _tuning.GridPx) : 0;
            int cellY = request.IsPlaced ? (int)MathF.Floor(request.Pos.Y / _tuning.GridPx) : 0;
            if (IsTooSoon(sound, cellX, cellY))
            {
                return false;
            }

            int slot = FindSlot(sound.Priority);
            if (slot < 0 && !request.IsMandatory)
            {
                return false;
            }

            if (slot >= 0)
            {
                _voices[slot] = new Voice
                {
                    Priority = sound.Priority, IsMandatory = request.IsMandatory, StartedAt = _time, EndsAt = _time + sound.LengthSeconds,
                    Gain = gain
                };
            }

            _recent[_nextRecent] = new Recent { Sound = sound, CellX = cellX, CellY = cellY, At = _time };
            _nextRecent = (_nextRecent + 1) % _recent.Length;
            return true;
        }

        private bool IsTooSoon(SoundDef sound, int cellX, int cellY)
        {
            for (int i = 0; i < _recent.Length; i++)
            {
                bool isHere = sound.IsGapEverywhere || _recent[i].CellX == cellX && _recent[i].CellY == cellY;
                if (_recent[i].Sound == sound && isHere && _time - _recent[i].At < sound.MinGapSeconds)
                {
                    return true;
                }
            }

            return false;
        }

        // Freie Stimme, sonst die unwichtigste und darunter die älteste, sofern der Neue mindestens so wichtig ist.
        private int FindSlot(int priority)
        {
            int best = -1;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].EndsAt <= _time)
                {
                    return i;
                }

                bool mayYield = !_voices[i].IsMandatory && _voices[i].Priority <= priority;
                if (mayYield && (best < 0 || _voices[i].Priority < _voices[best].Priority
                    || (_voices[i].Priority == _voices[best].Priority && _voices[i].StartedAt < _voices[best].StartedAt)))
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Hält eine belegte Stimme.</summary>
        private struct Voice
        {
            public int Priority;
            public bool IsMandatory;
            public float StartedAt;
            public float EndsAt;
            public float Gain;
        }

        /// <summary>Merkt, wann welcher Klang wo zuletzt begann.</summary>
        private struct Recent
        {
            public SoundDef Sound;
            public int CellX;
            public int CellY;
            public float At;
        }
    }
}
