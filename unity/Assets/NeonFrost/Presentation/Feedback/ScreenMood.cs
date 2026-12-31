using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Feedback
{
    /// <summary>
    /// Führt, was über dem ganzen Bild liegt: den kurzen Blitz großer Explosionen, die rote Randfärbung des Verletzten und
    /// das Ausgrauen, wenn beide am Boden liegen. Die Option "Blitze" schwächt alles ab.
    /// </summary>
    internal sealed class ScreenMood
    {
        private static readonly Rgba ExplosionColor = new Rgba(255, 217, 153);

        private readonly FeedbackTuning _tuning;
        private readonly float[] _hurt = new float[2];
        private float _flash;
        private Rgba _flashColor = ExplosionColor;
        private float _seconds;

        public ScreenMood(FeedbackTuning tuning)
        {
            _tuning = tuning;
        }

        /// <summary>Faktor auf Vollbildblitze.</summary>
        public float FlashFactor { get; set; } = 1f;

        /// <summary>Faktor auf die rote Randfärbung.</summary>
        public float HurtFactor { get; set; } = 1f;

        public void Clear()
        {
            _flash = 0f;
            _hurt[0] = 0f;
            _hurt[1] = 0f;
        }

        /// <summary>Ein stärkerer laufender Blitz bleibt; Blitze addieren sich nie.</summary>
        public void Flash(float strength)
        {
            Flash(strength, ExplosionColor);
        }

        /// <summary>Blitz in eigener Farbe: Wetterleuchten, Rückkehr des Stroms.</summary>
        public void Flash(float strength, Rgba color)
        {
            if (strength > _flash)
            {
                _flash = strength;
                _flashColor = color;
            }
        }

        public void Hurt(BrotherId brother)
        {
            _hurt[(int)brother] = 1f;
        }

        public void Update(float deltaSeconds)
        {
            _seconds += deltaSeconds;
            _flash = MathF.Max(0f, _flash - _tuning.FlashDecayPerSecond * deltaSeconds);
            for (int i = 0; i < _hurt.Length; i++)
            {
                _hurt[i] = MathF.Max(0f, _hurt[i] - deltaSeconds / _tuning.HurtVignetteSeconds);
            }
        }

        public void Paint(FramePlan plan, FloorState floor)
        {
            PostValues post = plan.Post;
            post.Flash = MathUtil.Clamp01(_flash * FlashFactor);
            post.FlashColor = _flashColor;
            post.Saturation = AreAllDown(floor) ? _tuning.DownSaturation : 1f;
            plan.Post = post;

            // Der rote Rand atmet ruhig, statt starr zu stehen.
            float breath = 1f - _tuning.HurtPulseDepth + _tuning.HurtPulseDepth * MathF.Sin(_seconds * _tuning.HurtPulsePerSecond);
            for (int i = 0; i < plan.ViewCount; i++)
            {
                ViewPlan view = plan.View(i);
                view.HurtVignette = HurtOf(floor, view.Brother) * HurtFactor * breath;
            }
        }

        private static bool AreAllDown(FloorState floor)
        {
            for (int i = 0; i < floor.Players.Count; i++)
            {
                if (!floor.Players[i].IsDowned)
                {
                    return false;
                }
            }

            return floor.Players.Count > 0;
        }

        private float HurtOf(FloorState floor, int brother)
        {
            float strongest = 0f;
            for (int i = 0; i < floor.Players.Count; i++)
            {
                Player player = floor.Players[i];
                int slot = (int)player.Brother;
                if (brother != ViewPlan.BothBrothers && brother != slot)
                {
                    continue;
                }

                bool isLow = !player.IsDowned && player.HealthFraction < _tuning.LowHealthFraction;
                strongest = MathF.Max(strongest, _hurt[slot] * _tuning.HurtVignette + (isLow ? _tuning.LowHealthVignette : 0f));
            }

            return MathUtil.Clamp01(strongest);
        }
    }
}
