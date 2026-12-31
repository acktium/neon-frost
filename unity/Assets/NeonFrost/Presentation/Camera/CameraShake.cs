using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Camera
{
    /// <summary>
    /// Rechnet das Bildwackeln als Zusatzversatz in logischen Bildpixeln: ein gedämpftes Zittern und ein gerichteter Stoß,
    /// beide mit hartem Deckel, damit das Bild lesbar bleibt.
    /// </summary>
    public sealed class CameraShake
    {
        private const float MinVisibleTremor = 0.3f;
        private const float TremorDecayShare = 6f;
        private const float KickFlattenY = 0.7f;

        private float _tremor;
        private Vec2 _kick;
        private float _phase;

        // Deckel, Faktoren und Abklingen sind einstellbar, damit tuning/feedback.json die einzige
        // Quelle ist (TunedRules.Apply). Die Vorgaben hier gelten nur für Tests ohne Inhalte.
        public float MaxTremor { get; set; } = 7f;
        public float TremorPerStrength { get; set; } = 0.45f;
        public float TremorDecay { get; set; } = 18f;
        public float MaxKick { get; set; } = 4.5f;
        public float KickPerStrength { get; set; } = 0.38f;
        public float KickDecay { get; set; } = 11f;

        /// <summary>Komfortstufe: 0 aus, 0,35 sanft, 1 normal.</summary>
        public float Comfort { get; set; } = 1f;

        public Vec2 Offset
        {
            get
            {
                if (_tremor <= MinVisibleTremor)
                {
                    return _kick;
                }

                // Zwei überlagerte Schwingungen statt Zufall: zittert, springt aber nicht.
                float x = (MathF.Sin(_phase * 127.1f) + 0.5f * MathF.Sin(_phase * 311.7f)) / 1.5f;
                float y = (MathF.Cos(_phase * 149.3f) + 0.5f * MathF.Sin(_phase * 271.9f)) / 1.5f;
                return _kick + new Vec2(x, y) * _tremor;
            }
        }

        /// <summary>Wackelt ungerichtet; eine schwächere Erschütterung ändert eine laufende stärkere nicht.</summary>
        public void Shake(float strength)
        {
            _tremor = MathF.Min(MaxTremor, MathF.Max(_tremor, strength * TremorPerStrength * Comfort));
        }

        /// <summary>Wackelt und stößt das Bild zusätzlich in eine Richtung.</summary>
        public void Shake(float strength, Vec2 direction)
        {
            Shake(strength);
            Vec2 unit = direction.Normalized;
            float length = MathF.Min(MaxKick, strength * KickPerStrength) * Comfort;
            _kick = (_kick + new Vec2(unit.X, unit.Y * KickFlattenY) * length).ClampLength(MaxKick);
        }

        public void Update(float deltaSeconds)
        {
            _tremor = MathF.Max(0f, _tremor - (TremorDecay + TremorDecayShare * _tremor) * deltaSeconds);
            _kick *= MathF.Exp(-KickDecay * deltaSeconds);
            _phase = _tremor > 0f ? _phase + deltaSeconds : 0f;
        }

        /// <summary>Beendet jedes Wackeln sofort (Pause, neue Ebene).</summary>
        public void Clear()
        {
            _tremor = 0f;
            _kick = Vec2.Zero;
            _phase = 0f;
        }
    }
}
