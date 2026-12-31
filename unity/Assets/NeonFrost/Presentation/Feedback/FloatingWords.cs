using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Feedback
{
    /// <summary>
    /// Zeigt kurze Wörter an einem Ort der Welt: IMMUN, ABGESCHIRMT, VERRIEGELT. Dasselbe Wort kommt über derselben Stelle
    /// erst nach einer Pause wieder, damit Dauerfeuer keine Textwand baut.
    /// </summary>
    internal sealed class FloatingWords
    {
        private const int Capacity = 12;
        private const float BoxWidth = 340f;
        private const float BoxHeight = 24f;
        private const float FadeShare = 0.35f;

        private static readonly Rgba ShadowColor = new Rgba(8, 8, 16, 200);

        private readonly FeedbackTuning _tuning;
        private readonly Entry[] _all = new Entry[Capacity];
        private int _next;

        public FloatingWords(FeedbackTuning tuning)
        {
            _tuning = tuning;
        }

        public void Clear()
        {
            Array.Clear(_all, 0, _all.Length);
        }

        /// <param name="ownerId">Figur, über der das Wort steht; 0 für einen Ort, dann zählt der Ort.</param>
        public void Show(int ownerId, Vec2 pos, string text, float size, Rgba color)
        {
            for (int i = 0; i < _all.Length; i++)
            {
                bool isSamePlace = ownerId != 0 ? _all[i].OwnerId == ownerId : _all[i].OwnerId == 0 && _all[i].Pos == pos;
                if (_all[i].Text == text && isSamePlace && _all[i].Age < _tuning.WordGapSeconds)
                {
                    return;
                }
            }

            _all[_next] = new Entry { OwnerId = ownerId, Pos = pos, Text = text, Size = size, Color = color };
            _next = (_next + 1) % _all.Length;
        }

        public void Update(float deltaSeconds)
        {
            for (int i = 0; i < _all.Length; i++)
            {
                _all[i].Age += deltaSeconds;
            }
        }

        public void Paint(FramePlan plan)
        {
            for (int v = 0; v < plan.ViewCount; v++)
            {
                ViewPlan view = plan.View(v);
                for (int i = 0; i < _all.Length; i++)
                {
                    ref Entry entry = ref _all[i];
                    Vec2 at = view.WorldToLogical(entry.Pos - new Vec2(0f, entry.Age * _tuning.NumberRisePxPerSecond));
                    if (entry.Text != null && entry.Age < _tuning.NumberSeconds && view.LogicalRect.Contains(at)
                        && !(entry.OwnerId != 0 && plan.IsUnderRoof(entry.Pos)))
                    {
                        PaintOne(plan, entry, at);
                    }
                }
            }
        }

        private void PaintOne(FramePlan plan, in Entry entry, Vec2 at)
        {
            float strength = MathUtil.Clamp01((1f - entry.Age / _tuning.NumberSeconds) / FadeShare);
            RectF box = RectF.FromCenter(at, BoxWidth, BoxHeight);
            var shadow = new RectF(box.X + 1.5f, box.Y + 1.5f, box.Width, box.Height);
            plan.Ui.Add(UiItem.Text(shadow, entry.Text, entry.Size, ShadowColor.Faded(strength), UiAlign.Center));
            plan.Ui.Add(UiItem.Text(box, entry.Text, entry.Size, entry.Color.Faded(strength), UiAlign.Center));
        }

        /// <summary>Beschreibt ein schwebendes Wort.</summary>
        private struct Entry
        {
            public int OwnerId;
            public Vec2 Pos;
            public string Text;
            public float Size;
            public Rgba Color;
            public float Age;
        }
    }
}
