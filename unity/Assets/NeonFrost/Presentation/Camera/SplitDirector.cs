using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Camera
{
    /// <summary>Trägt, was der SplitDirector in einem Bild wissen muss.</summary>
    public struct SplitInput
    {
        public Vec2 FirstPosition;
        public Vec2 SecondPosition;
        public bool BossFight;

        /// <summary>Sichtbare Welt im gemeinsamen Bild in Weltpixeln, an der die Schwellen gemessen werden.</summary>
        public Vec2 ViewSize;

        /// <summary>Mitte des gemeinsamen Bildes; hinkt dem nach, der wegläuft.</summary>
        public Vec2 SharedCenter;
    }

    /// <summary>
    /// Entscheidet, ob das Bild geteilt ist, wem welche Hälfte gehört und wie weit der Übergang ist.
    /// Hält das Spiel nie an und tauscht im geteilten Bild nie die Seiten.
    /// </summary>
    public sealed class SplitDirector
    {
        private const float LongAgo = 3600f;

        private readonly SplitRules _rules;
        private float _progress;
        private int _firstHalfBrother;

        public SplitDirector(SplitRules rules)
        {
            _rules = rules;
            SecondsSinceChange = LongAgo;
            SecondsSinceSplit = LongAgo;
        }

        /// <summary>Wahr, sobald geteilt ist oder gerade geteilt wird; falsch, sobald vereint wird.</summary>
        public bool WantsSplit { get; private set; }

        /// <summary>Wahr, solange zwei Hälften gezeichnet werden, auch noch während des Vereinens.</summary>
        public bool ShowsHalves => _progress > 0f;

        /// <summary>Weich gerechneter Übergang: 0 gemeinsames Bild, 1 zwei fertige Hälften.</summary>
        public float Blend => MathUtil.SmoothStep(0f, 1f, _progress);

        /// <summary>Gleichmäßig laufender Übergang 0..1, für die wachsende Trennlinie.</summary>
        public float Progress => _progress;

        public SplitAxis Axis { get; private set; }
        public float SecondsSinceChange { get; private set; }

        /// <summary>Zeit seit Beginn der letzten Teilung, für Rahmen und Namensschild.</summary>
        public float SecondsSinceSplit { get; private set; }

        /// <summary>Punkt der Trennlinie (0..1), auf dessen Höhe der Weggelaufene stand.</summary>
        public float DividerOrigin { get; private set; } = 0.5f;

        /// <summary>Bruder (0 oder 1), dem die Hälfte gehört; Hälfte 0 ist links bzw. oben.</summary>
        public int BrotherOfHalf(int half)
        {
            return half == 0 ? _firstHalfBrother : 1 - _firstHalfBrother;
        }

        /// <summary>Neue Ebene oder neuer Lauf: ohne Übergang in den Ruhezustand der gewählten Einstellung.</summary>
        public void Reset(SplitOptions options)
        {
            WantsSplit = options.Mode == SplitMode.Always;
            _progress = WantsSplit ? 1f : 0f;
            _firstHalfBrother = options.LeftBrother;
            Axis = options.Axis;
            SecondsSinceChange = LongAgo;
            SecondsSinceSplit = LongAgo;
            DividerOrigin = 0.5f;
        }

        public void Update(in SplitInput input, SplitOptions options, float deltaSeconds)
        {
            SecondsSinceChange = MathF.Min(LongAgo, SecondsSinceChange + deltaSeconds);
            SecondsSinceSplit = MathF.Min(LongAgo, SecondsSinceSplit + deltaSeconds);

            bool wants = Decide(input, options.Mode);
            if (wants != WantsSplit)
            {
                WantsSplit = wants;
                SecondsSinceChange = 0f;
                if (wants && _progress <= 0f)
                {
                    BeginSplit(input, options);
                }
            }

            // Wer in den Optionen umstellt, will die Wirkung sofort sehen; sonst bleibt alles bis zum Vereinen.
            Axis = options.Axis;
            if (options.Mode == SplitMode.Always)
            {
                _firstHalfBrother = options.LeftBrother;
            }

            float step = deltaSeconds / _rules.BlendSeconds(options.Blend);
            _progress = MathUtil.Approach(_progress, WantsSplit ? 1f : 0f, step);
        }

        private bool Decide(in SplitInput input, SplitMode mode)
        {
            if (mode == SplitMode.Always)
            {
                return true;
            }

            float width = MathF.Abs(input.FirstPosition.X - input.SecondPosition.X) / input.ViewSize.X;
            float height = MathF.Abs(input.FirstPosition.Y - input.SecondPosition.Y) / input.ViewSize.Y;
            bool close = width < _rules.MergeWidth && height < _rules.MergeHeight;
            if (mode == SplitMode.Never)
            {
                // Umgestellt, während die Brüder getrennt sind: geteilt bleiben, bis sie sich treffen.
                return WantsSplit && !close;
            }

            if (WantsSplit)
            {
                float wait = input.BossFight ? _rules.BossMergeSeconds : _rules.MinSeconds;
                return !(close && SecondsSinceChange > wait);
            }

            bool instant = width > _rules.InstantWidth || height > _rules.InstantHeight;
            bool apart = width > _rules.SplitWidth || height > _rules.SplitHeight;
            return instant || (apart && SecondsSinceChange > _rules.MinSeconds);
        }

        private void BeginSplit(in SplitInput input, SplitOptions options)
        {
            bool sideBySide = options.Axis == SplitAxis.SideBySide;
            Vec2 delta = input.SecondPosition - input.FirstPosition;
            float along = sideBySide ? delta.X : delta.Y;
            float across = sideBySide ? delta.Y : delta.X;
            float view = sideBySide ? input.ViewSize.X : input.ViewSize.Y;
            bool clear = MathF.Abs(along) > _rules.SideMinShare * view
                && MathF.Abs(along) > _rules.SideMinRatio * MathF.Abs(across);
            _firstHalfBrother = clear ? (along >= 0f ? 0 : 1) : options.LeftBrother;

            Vec2 center = input.SharedCenter;
            bool firstIsFar = Vec2.DistanceSquared(input.FirstPosition, center) >= Vec2.DistanceSquared(input.SecondPosition, center);
            Vec2 offset = (firstIsFar ? input.FirstPosition : input.SecondPosition) - center;
            float share = sideBySide ? offset.Y / input.ViewSize.Y : offset.X / input.ViewSize.X;
            DividerOrigin = MathUtil.Clamp01(0.5f + share);
            SecondsSinceSplit = 0f;
        }
    }
}
