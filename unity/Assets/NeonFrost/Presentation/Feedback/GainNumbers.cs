using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Feedback
{
    /// <summary>Nennt, was ein Bruder dazubekommt.</summary>
    internal enum GainKind
    {
        Health,
        Shield,
        Credits
    }

    /// <summary>
    /// Zeigt über einem Bruder, was er gerade bekam: "+55 LP", "+60 Schild", "+14 Cr". Je Art gibt es nur eine Zahl; was
    /// schnell nacheinander kommt, zählt zusammen. Langsames Heilen von selbst bleibt still, sonst stünde dort immer etwas.
    /// </summary>
    internal sealed class GainNumbers
    {
        private const int KindCount = 3;
        private const float AboveFootPx = 84f;
        private const float RowPx = 17f;
        private const float BoxWidth = 160f;
        private const float BoxHeight = 24f;
        private const float FontSize = 16f;
        private const float FadeShare = 0.35f;

        private static readonly IReadOnlyList<string> Keys = new[] { "hud.gain_health", "hud.gain_shield", "hud.gain_credits" };
        private static readonly Rgba ShadowColor = new Rgba(8, 8, 16, 200);

        private readonly FeedbackTuning _tuning;
        private readonly UiTexts _texts;
        private readonly Entry[] _all = new Entry[DeviceSeats.BrotherCount * KindCount];

        public GainNumbers(FeedbackTuning tuning, UiTexts texts)
        {
            _tuning = tuning;
            _texts = texts;
        }

        public void Clear()
        {
            Array.Clear(_all, 0, _all.Length);
        }

        /// <summary>Nimmt einen Zugewinn auf; Ausgaben und Leeres zählen nicht.</summary>
        public void Add(BrotherId brother, GainKind kind, float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            ref Entry entry = ref _all[(int)brother * KindCount + (int)kind];
            if (entry.Amount <= 0f || entry.GrowsSince >= _tuning.NumberGrowMaxSeconds)
            {
                entry = default;
            }

            entry.Amount += amount;
            entry.Age = 0f;
        }

        public void Update(float deltaSeconds)
        {
            for (int i = 0; i < _all.Length; i++)
            {
                ref Entry entry = ref _all[i];
                entry.Age += deltaSeconds;
                entry.GrowsSince += deltaSeconds;
                if (entry.Age >= _tuning.NumberSeconds)
                {
                    entry = default;
                }
            }
        }

        /// <summary>Hängt die Zahlen an die Oberfläche; sie gehen mit dem Bruder mit.</summary>
        public void Paint(FramePlan plan, FloorState floor)
        {
            for (int i = 0; i < floor.Players.Count; i++)
            {
                Player player = floor.Players[i];
                int row = 0;
                for (int kind = 0; kind < KindCount; kind++)
                {
                    ref Entry entry = ref _all[(int)player.Brother * KindCount + kind];
                    float least = kind == (int)GainKind.Credits ? 1f : _tuning.GainNumberMin;
                    if (entry.Amount < least)
                    {
                        continue;
                    }

                    PaintOne(plan, player.Pos - new Vec2(0f, AboveFootPx + row * RowPx), entry, kind);
                    row++;
                }
            }
        }

        private void PaintOne(FramePlan plan, Vec2 pos, in Entry entry, int kind)
        {
            float strength = MathUtil.Clamp01((1f - entry.Age / _tuning.NumberSeconds) / FadeShare);
            Rgba color = kind == (int)GainKind.Health ? HudStyle.Good : kind == (int)GainKind.Shield ? HudStyle.Shield : HudStyle.Amber;
            string text = _texts.Fill(Keys[kind], (int)MathF.Round(entry.Amount));
            for (int i = 0; i < plan.ViewCount; i++)
            {
                ViewPlan view = plan.View(i);
                Vec2 at = view.WorldToLogical(pos - new Vec2(0f, entry.GrowsSince * _tuning.NumberRisePxPerSecond));
                if (!view.LogicalRect.Contains(at))
                {
                    continue;
                }

                RectF box = RectF.FromCenter(at, BoxWidth, BoxHeight);
                var shadow = new RectF(box.X + 1.5f, box.Y + 1.5f, box.Width, box.Height);
                plan.Ui.Add(UiItem.Text(shadow, text, FontSize, ShadowColor.Faded(strength), UiAlign.Center));
                plan.Ui.Add(UiItem.Text(box, text, FontSize, color.Faded(strength), UiAlign.Center));
            }
        }

        /// <summary>Hält, was eine Art Zugewinn gerade zusammenzählt.</summary>
        private struct Entry
        {
            public float Amount;
            public float Age;
            public float GrowsSince;
        }
    }
}
