using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Zeigt, was Figuren sagen, als kurze Zeile über ihrem Kopf; höchstens drei zugleich, damit das Bild ruhig bleibt.
    /// Wer unter einem geschlossenen Dach spricht, verrät sich nicht.</summary>
    public sealed class BarkPainter
    {
        private const int MaxShown = 3;
        private const float FadeSeconds = 0.3f;
        private const float Height = 20f;

        private readonly UiTexts _texts;
        private readonly float _defaultSeconds;
        private readonly Bark[] _barks = new Bark[MaxShown];

        private readonly float _witnessSeconds;

        /// <param name="witnessSeconds">So lange steht über einem Zeugen, dass er eine Tat meldet.</param>
        public BarkPainter(UiTexts texts, float defaultSeconds, float witnessSeconds)
        {
            _defaultSeconds = defaultSeconds;
            _texts = texts;
            _witnessSeconds = witnessSeconds;
        }

        public void Clear()
        {
            Array.Clear(_barks, 0, _barks.Length);
        }

        public void Read(in SimEvent simEvent)
        {
            if (simEvent.Kind == SimEventKind.WitnessReported)
            {
                Say(simEvent.SourceId, _texts.Get("wanted.witness_calls"), _witnessSeconds);
                return;
            }

            if (simEvent.Kind != SimEventKind.Bark || simEvent.Key.Length == 0)
            {
                return;
            }

            Say(simEvent.SourceId, _texts.Get(simEvent.Key, Math.Max(0, (int)simEvent.Amount)),
                simEvent.Amount2 > 0f ? simEvent.Amount2 : _defaultSeconds);
        }

        private void Say(int sourceId, string text, float seconds)
        {
            // Wer schon spricht, bekommt seine neue Zeile; sonst weicht, wer am ehesten fertig ist.
            int slot = 0;
            for (int i = 0; i < _barks.Length; i++)
            {
                if (_barks[i].Left > 0f && _barks[i].SourceId == sourceId)
                {
                    slot = i;
                    break;
                }

                slot = _barks[i].Left < _barks[slot].Left ? i : slot;
            }

            _barks[slot] = new Bark { SourceId = sourceId, Text = text, Left = seconds };
        }

        public void Paint(List<UiItem> ui, in HudInput input)
        {
            for (int i = 0; i < _barks.Length; i++)
            {
                _barks[i].Left -= input.DeltaSeconds;
                if (_barks[i].Left > 0f && input.Floor.FindActor(_barks[i].SourceId) is Actor speaker && speaker.IsStanding
                    && !(speaker is Npc && input.Plan.IsUnderRoof(speaker.Pos)))
                {
                    for (int v = 0; v < input.Plan.ViewCount; v++)
                    {
                        PaintOne(ui, input.Plan.View(v), speaker, _barks[i]);
                    }
                }
            }
        }

        private static void PaintOne(List<UiItem> ui, ViewPlan view, Actor speaker, in Bark bark)
        {
            if (!HudLayout.IsVisible(view, speaker.Pos))
            {
                return;
            }

            RectF figure = HudLayout.FigureOf(view, speaker.Pos);
            float width = TextFit.Width(bark.Text, HudStyle.SmallFont) + 12f;
            float left = MathUtil.Clamp(figure.Center.X - width * 0.5f, view.LogicalRect.Left + 4f,
                Math.Max(view.LogicalRect.Left + 4f, view.LogicalRect.Right - width - 4f));
            var area = new RectF(left, figure.Top - Height - 14f, width, Height);
            float strength = MathUtil.Clamp01(bark.Left / FadeSeconds);
            ui.Add(UiItem.Panel(area, HudStyle.Panel.Faded(strength * 0.8f)));
            ui.Add(UiItem.Text(area, bark.Text, HudStyle.SmallFont, HudStyle.Text.Faded(strength), UiAlign.Center));
        }

        /// <summary>Hält eine gesprochene Zeile.</summary>
        private struct Bark
        {
            public int SourceId;
            public string Text;
            public float Left;
        }
    }
}
