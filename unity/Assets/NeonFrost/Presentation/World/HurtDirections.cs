using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Zeigt um einen Bruder, woher er getroffen wurde: ein roter Bogen mit heller Spitze, breiter bei schweren Treffern.
    /// Treffer aus fast derselben Richtung erneuern den Bogen; im geteilten Bild steht er nur in der eigenen Hälfte.
    /// </summary>
    internal sealed class HurtDirections
    {
        public const int MaxPerBrother = 4;

        private const int BrotherCount = 2;
        private const int Bands = 5;
        private const float RimPx = 2f;

        private static readonly Rgba Fill = new Rgba(255, 64, 54);
        private static readonly Rgba Rim = new Rgba(255, 235, 220);

        private readonly FeedbackTuning _tuning;
        private readonly DirectionArcTuning _arc;
        private readonly ShapePen _pen;
        private readonly Mark[] _all = new Mark[BrotherCount * MaxPerBrother];

        public HurtDirections(FeedbackTuning tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _arc = tuning.DirectionArc;
            _pen = new ShapePen(sprites) { Layer = SpriteLayer.Overhead };
        }

        public void Clear()
        {
            Array.Clear(_all, 0, _all.Length);
        }

        /// <summary>Zahl der Bögen, die um diesen Bruder gerade stehen.</summary>
        public int CountOf(BrotherId brother)
        {
            int count = 0;
            for (int i = 0; i < MaxPerBrother; i++)
            {
                count += _all[(int)brother * MaxPerBrother + i].Left > 0f ? 1 : 0;
            }

            return count;
        }

        /// <summary>Richtung zur Quelle (Bogenmaß) und Stärke des stärksten Bogens dieses Bruders.</summary>
        internal (float Angle, float Strength) StrongestOf(BrotherId brother)
        {
            Mark strongest = default;
            for (int i = 0; i < MaxPerBrother; i++)
            {
                Mark mark = _all[(int)brother * MaxPerBrother + i];
                strongest = mark.Left > 0f && mark.Strength > strongest.Strength ? mark : strongest;
            }

            return (strongest.Angle, strongest.Strength);
        }

        /// <param name="towards">Vom Bruder zur Quelle des Treffers.</param>
        /// <param name="damage">Verlorenes Leben und Schild zusammen.</param>
        public void Add(Player player, Vec2 towards, float damage)
        {
            if (towards.LengthSquared < 0.0001f || player.IsDowned)
            {
                return;
            }

            float full = MathF.Max(1f, player.MaxHealth * _tuning.DirectionFullHealthShare);
            float strength = _arc.MinStrength + (1f - _arc.MinStrength) * MathF.Min(1f, damage / full);
            float angle = towards.Angle;
            int first = (int)player.Brother * MaxPerBrother;
            int slot = first;
            for (int i = first; i < first + MaxPerBrother; i++)
            {
                if (_all[i].Left > 0f && MathF.Abs(MathUtil.WrapAngle(angle - _all[i].Angle)) < _tuning.DirectionMergeRadians)
                {
                    strength = MathF.Max(strength, _all[i].Strength);
                    slot = i;
                    break;
                }

                // Ist kein Platz frei, weicht der älteste Bogen.
                slot = _all[i].Left < _all[slot].Left ? i : slot;
            }

            _all[slot] = new Mark { Angle = angle, Strength = strength, Left = _tuning.DirectionSeconds };
        }

        public void Update(FloorState floor, float deltaSeconds)
        {
            for (int i = 0; i < _all.Length; i++)
            {
                _all[i].Left = MathF.Max(0f, _all[i].Left - deltaSeconds);
            }

            for (int i = 0; i < floor.Players.Count; i++)
            {
                if (floor.Players[i].IsDowned)
                {
                    Array.Clear(_all, (int)floor.Players[i].Brother * MaxPerBrother, MaxPerBrother);
                }
            }
        }

        public void Paint(PaintScene scene, ViewPlan view)
        {
            for (int i = 0; i < scene.Floor.Players.Count; i++)
            {
                Player player = scene.Floor.Players[i];
                int slot = (int)player.Brother;
                Vec2 center = scene.Between(player.PrevPos, player.Pos) - new Vec2(0f, _arc.CenterAboveFootPx);
                bool isOwnView = view.Brother == ViewPlan.BothBrothers || view.Brother == slot;
                for (int k = 0; k < MaxPerBrother && isOwnView && scene.Reach.Contains(center); k++)
                {
                    ref Mark mark = ref _all[slot * MaxPerBrother + k];
                    if (mark.Left > 0f)
                    {
                        PaintMark(scene.Canvas, center, mark);
                    }
                }
            }
        }

        private void PaintMark(ViewCanvas canvas, Vec2 center, in Mark mark)
        {
            float visible = MathUtil.Clamp01(mark.Left / _tuning.DirectionSeconds) * (0.45f + 0.55f * mark.Strength) * 0.92f;
            float outer = _arc.OuterPx + _arc.OuterStrongPx * mark.Strength;
            float half = _arc.HalfAngleRadians + _arc.HalfAngleStrongRadians * mark.Strength;
            float from = mark.Angle - half;
            float to = mark.Angle + half;
            float band = (outer - _arc.InnerPx) / Bands;
            for (int i = 0; i < Bands; i++)
            {
                _pen.Arc(canvas, center, _arc.InnerPx + band * (i + 0.5f), from, to, band, Fill.Faded(visible));
            }

            Rgba rim = Rim.Faded(visible);
            _pen.Arc(canvas, center, _arc.InnerPx, from, to, RimPx, rim);
            _pen.Arc(canvas, center, outer, from, to, RimPx, rim);
            Vec2 direction = Vec2.FromAngle(mark.Angle);
            Vec2 tip = center + direction * (outer + _arc.TipPx);
            Vec2 back = direction * -_arc.TipPx;
            _pen.Line(canvas, tip, tip + back.Rotate(0.6f), RimPx * 1.5f, rim);
            _pen.Line(canvas, tip, tip + back.Rotate(-0.6f), RimPx * 1.5f, rim);
        }

        /// <summary>Beschreibt einen Bogen.</summary>
        private struct Mark
        {
            public float Angle;
            public float Strength;
            public float Left;
        }
    }
}
