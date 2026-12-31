using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeigt immer nur eine Meldung und merkt sich höchstens zwei weitere (W-10). Wichtigkeit 3 verdrängt sofort, die
    /// verdrängte Meldung kommt danach wieder. Läuft etwas über, entfällt die älteste der unwichtigsten.
    /// </summary>
    public sealed class ToastQueue
    {
        /// <summary>Sichtbare und wartende Meldungen zusammen.</summary>
        public const int Capacity = 3;

        public const int MaxImportance = 3;

        private readonly FeedbackTuning _tuning;
        private readonly List<Toast> _waiting = new List<Toast>(Capacity + 1);
        private Toast _shown;

        public ToastQueue(FeedbackTuning tuning)
        {
            _tuning = tuning;
        }

        /// <summary>Sichtbarer Text; null, wenn gerade keiner zu sehen ist.</summary>
        public string Current => _shown.Text;

        public int CurrentImportance => _shown.Importance;
        public float SecondsLeft => _shown.SecondsLeft;

        /// <summary>Sichtbare und wartende Meldungen.</summary>
        public int Count => _waiting.Count + (_shown.Text == null ? 0 : 1);

        /// <summary>Stellt eine Meldung an. Derselbe Text, solange er noch sichtbar ist oder wartet, zählt nicht noch einmal.</summary>
        public void Show(string text, int importance)
        {
            if (string.IsNullOrEmpty(text) || IsKnown(text))
            {
                return;
            }

            int level = Math.Max(0, Math.Min(MaxImportance, importance));
            var toast = new Toast { Text = text, Importance = level, SecondsLeft = ReadingSeconds(text, level) };
            if (level == MaxImportance && _shown.Text != null && _shown.Importance < level)
            {
                _waiting.Insert(0, _shown);
                _shown = toast;
            }
            else
            {
                _waiting.Add(toast);
            }

            DropOverflow();
        }

        /// <param name="isHeld">Wahr, solange der Name der Ebene zu lesen ist: Dann erscheint nichts und nichts altert.</param>
        public void Update(float deltaSeconds, bool isHeld)
        {
            if (isHeld)
            {
                return;
            }

            if (_shown.Text != null)
            {
                _shown.SecondsLeft -= deltaSeconds;
                if (_shown.SecondsLeft > 0f)
                {
                    return;
                }

                _shown = default;
            }

            if (_waiting.Count > 0)
            {
                int next = Next();
                _shown = _waiting[next];
                _waiting.RemoveAt(next);
            }
        }

        public void Clear()
        {
            _waiting.Clear();
            _shown = default;
        }

        private bool IsKnown(string text)
        {
            bool isKnown = string.Equals(_shown.Text, text, StringComparison.Ordinal);
            for (int i = 0; i < _waiting.Count; i++)
            {
                isKnown |= string.Equals(_waiting[i].Text, text, StringComparison.Ordinal);
            }

            return isKnown;
        }

        // Eine kurze Meldung steht so lange, wie sie wichtig ist, eine lange, bis man sie gelesen hat.
        private float ReadingSeconds(string text, int level)
        {
            return Math.Max(SecondsOf(level), text.Length * _tuning.SecondsPerLetter);
        }

        private float SecondsOf(int importance)
        {
            return importance == 0 ? _tuning.NoticeShortSeconds
                : importance == 2 ? _tuning.NoticeImportantSeconds
                : importance == MaxImportance ? _tuning.NoticeUrgentSeconds
                : _tuning.NoticeSeconds;
        }

        // Wichtigste zuerst, bei gleicher Wichtigkeit die älteste.
        private int Next()
        {
            int best = 0;
            for (int i = 1; i < _waiting.Count; i++)
            {
                if (_waiting[i].Importance > _waiting[best].Importance)
                {
                    best = i;
                }
            }

            return best;
        }

        private void DropOverflow()
        {
            while (Count > Capacity)
            {
                int least = 0;
                for (int i = 1; i < _waiting.Count; i++)
                {
                    if (_waiting[i].Importance < _waiting[least].Importance)
                    {
                        least = i;
                    }
                }

                _waiting.RemoveAt(least);
            }
        }

        /// <summary>Hält eine Meldung und ihre Restzeit.</summary>
        private struct Toast
        {
            public string Text;
            public int Importance;
            public float SecondsLeft;
        }
    }
}
