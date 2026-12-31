using System;
using System.Globalization;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Feedback
{
    /// <summary>
    /// Zeigt Schadenszahlen über den Getroffenen. Schnelle Treffer an derselben Figur werden zu einer Zahl zusammengezählt,
    /// höchstens so viele stehen übereinander, wie numberStackMax erlaubt; gezeigt wird, was wirklich verloren ging. Unter
    /// einem geschlossenen Dach bleibt es still.
    /// </summary>
    internal sealed class DamageNumbers
    {
        public const int Capacity = 26;
        private const int CachedNumbers = 1000;

        // Ab diesem Rang (stark, kritisch) zählt eine Zahl als groß.
        private const int LargeRank = 2;

        private const float AboveFootPx = 46f;
        private const float StackPx = 15f;
        private const float BoxWidth = 300f;
        private const float BoxHeight = 26f;
        private const float FadeShare = 0.35f;
        private const float WeakSize = 12f;
        private const float NormalSize = 15f;
        private const float StrongSize = 18f;
        private const float CritSize = 20f;

        private static readonly Rgba CritColor = new Rgba(255, 150, 60);
        private static readonly Rgba StrongColor = new Rgba(255, 235, 90);
        private static readonly Rgba NormalColor = new Rgba(255, 255, 255);
        private static readonly Rgba WeakColor = new Rgba(150, 155, 170);
        private static readonly Rgba ShieldColor = new Rgba(130, 195, 255);
        private static readonly Rgba ShadowColor = new Rgba(8, 8, 16, 200);

        private readonly FeedbackTuning _tuning;
        private readonly UiTexts _texts;
        private readonly Entry[] _all = new Entry[Capacity];

        // Zahlentexte entstehen einmal und werden behalten; je Bild entsteht so kein neuer Text.
        private readonly string[] _plain = new string[CachedNumbers];
        private readonly string[] _loud = new string[CachedNumbers];
        private readonly string[] _crit = new string[CachedNumbers];

        public DamageNumbers(FeedbackTuning tuning, UiTexts texts)
        {
            _tuning = tuning;
            _texts = texts;
        }

        public int Count { get; private set; }

        public void Clear()
        {
            Count = 0;
        }

        /// <summary>
        /// Nimmt einen Treffer auf, Dauerschaden nicht. Schild zählt mit, hat aber eine eigene Farbe, wenn er alles abfing.
        /// </summary>
        public void Add(in SimEvent hit)
        {
            float amount = hit.Amount + hit.Amount2;
            bool isResisted = (hit.Flags & HitFlags.Weak) != 0;
            if (amount <= 0f && !isResisted || (hit.Flags & HitFlags.OverTime) != 0)
            {
                return;
            }

            int stacked = 0;
            for (int i = Count - 1; i >= 0; i--)
            {
                ref Entry entry = ref _all[i];
                if (entry.TargetId != hit.TargetId)
                {
                    continue;
                }

                bool isSameKind = RankOf(hit.Flags) <= entry.Rank;
                if (entry.SinceHit < _tuning.NumberMergeSeconds && entry.GrowsSince < _tuning.NumberGrowMaxSeconds
                    && (isSameKind || stacked + 1 >= _tuning.NumberStackMax))
                {
                    Merge(ref entry, hit, amount);
                    return;
                }

                stacked++;
            }

            for (int i = 0; i < Count; i++)
            {
                if (_all[i].TargetId == hit.TargetId)
                {
                    _all[i].Lift += StackPx;
                }
            }

            if (stacked >= _tuning.NumberStackMax)
            {
                RemoveOldestOf(hit.TargetId);
            }

            MakeRoom(RankOf(hit.Flags) >= LargeRank);
            _all[Count] = new Entry
            {
                TargetId = hit.TargetId, Pos = hit.Pos, Amount = amount, Rank = RankOf(hit.Flags),
                Shield = hit.Amount2, IsShield = hit.Amount <= 0f
            };
            Count++;
        }

        public void Update(float deltaSeconds)
        {
            int kept = 0;
            for (int i = 0; i < Count; i++)
            {
                Entry entry = _all[i];
                entry.Age += deltaSeconds;
                entry.SinceHit += deltaSeconds;
                entry.GrowsSince += deltaSeconds;
                entry.Lift += _tuning.NumberRisePxPerSecond * deltaSeconds;
                if (entry.Age < _tuning.NumberSeconds)
                {
                    _all[kept] = entry;
                    kept++;
                }
            }

            Count = kept;
        }

        /// <summary>Hängt die Zahlen an die Oberfläche; jede erscheint nur in Ansichten, in denen ihr Ort zu sehen ist.</summary>
        public void Paint(FramePlan plan)
        {
            for (int v = 0; v < plan.ViewCount; v++)
            {
                ViewPlan view = plan.View(v);
                RectF rect = view.LogicalRect;
                for (int i = 0; i < Count; i++)
                {
                    ref Entry entry = ref _all[i];
                    Vec2 at = view.WorldToLogical(entry.Pos - new Vec2(0f, AboveFootPx + entry.Lift));
                    if (rect.Contains(at) && !plan.IsUnderRoof(entry.Pos))
                    {
                        PaintOne(plan, entry, at);
                    }
                }
            }
        }

        // 0 schwach, 1 normal, 2 stark, 3 kritisch; der höchste Rang einer zusammengezählten Zahl gewinnt.
        private static int RankOf(HitFlags flags)
        {
            return (flags & HitFlags.Crit) != 0 ? 3 : (flags & HitFlags.Strong) != 0 ? 2 : (flags & HitFlags.Weak) != 0 ? 0 : 1;
        }

        private static void Merge(ref Entry entry, in SimEvent hit, float amount)
        {
            entry.Amount += amount;
            entry.Shield += hit.Amount2;
            entry.Pos = hit.Pos;
            entry.Rank = Math.Max(entry.Rank, RankOf(hit.Flags));
            entry.IsShield &= hit.Amount <= 0f;
            entry.SinceHit = 0f;
            entry.Age = MathF.Min(entry.Age, 0.15f);
            entry.Lift = MathF.Min(entry.Lift, StackPx * 2f);
        }

        private void PaintOne(FramePlan plan, in Entry entry, Vec2 at)
        {
            float left = 1f - entry.Age / _tuning.NumberSeconds;
            float strength = MathUtil.Clamp01(left / FadeShare);
            float size = entry.Rank == 3 ? CritSize : entry.Rank == 2 ? StrongSize : entry.Rank == 1 ? NormalSize : WeakSize;
            Rgba color = entry.IsShield ? ShieldColor : entry.Rank == 3 ? CritColor : entry.Rank == 2 ? StrongColor
                : entry.Rank == 1 ? NormalColor : WeakColor;
            string text = TextOf(entry);
            RectF box = RectF.FromCenter(at, BoxWidth, BoxHeight);
            var shadow = new RectF(box.X + 1.5f, box.Y + 1.5f, box.Width, box.Height);
            plan.Ui.Add(UiItem.Text(shadow, text, size, ShadowColor.Faded(strength), UiAlign.Center));
            plan.Ui.Add(UiItem.Text(box, text, size, color.Faded(strength), UiAlign.Center));
        }

        private string TextOf(in Entry entry)
        {
            if (entry.Rank == 0 && entry.Amount < 1f)
            {
                return _texts.Get("hud.resisted");
            }

            string number = NumberOf(Math.Max(1, (int)MathF.Round(entry.Amount)), entry.Rank);
            int shield = (int)MathF.Round(entry.Shield);
            return shield < 1 ? number : _texts.Fill("hud.number_shield", "text", number, "n", _texts.Number(shield));
        }

        private string NumberOf(int number, int rank)
        {
            if (number >= CachedNumbers)
            {
                return number.ToString(CultureInfo.InvariantCulture);
            }

            string[] cache = rank == 3 ? _crit : rank == 2 ? _loud : _plain;
            string plain = _plain[number] ?? (_plain[number] = number.ToString(CultureInfo.InvariantCulture));
            return cache[number] ?? (cache[number] = rank == 3 ? _texts.Fill("hud.number_crit", "n", plain) : plain + "!");
        }

        // Kleine und große Zahlen haben eigene Grenzen: So verdrängt Dauerfeuer nie den kritischen Treffer.
        private void MakeRoom(bool isLarge)
        {
            int same = 0;
            int oldest = 0;
            for (int i = Count - 1; i >= 0; i--)
            {
                if (_all[i].Rank >= LargeRank == isLarge)
                {
                    same++;
                    oldest = i;
                }
            }

            if (same >= (isLarge ? _tuning.NumberLargeMax : _tuning.NumberSmallMax))
            {
                RemoveAt(oldest);
            }
        }

        private void RemoveOldestOf(int targetId)
        {
            for (int i = 0; i < Count; i++)
            {
                if (_all[i].TargetId == targetId)
                {
                    RemoveAt(i);
                    return;
                }
            }
        }

        private void RemoveAt(int index)
        {
            Array.Copy(_all, index + 1, _all, index, Count - index - 1);
            Count--;
        }

        /// <summary>Beschreibt eine schwebende Zahl.</summary>
        private struct Entry
        {
            public int TargetId;
            public Vec2 Pos;
            public float Amount;

            /// <summary>Teil von Amount, den der Schild abfing.</summary>
            public float Shield;
            public int Rank;
            public bool IsShield;
            public float Age;
            public float SinceHit;
            public float GrowsSince;
            public float Lift;
        }
    }
}
