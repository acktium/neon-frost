using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet die Leiste des wachen Bosses: Name, Leben in Zahlen, Marken für Phasen und Helfer, darunter, was er gerade
    /// tut und ob man ihn angreifen kann.
    /// </summary>
    public sealed class BossPanel
    {
        private readonly UiTexts _texts;

        public BossPanel(UiTexts texts)
        {
            _texts = texts;
        }

        public void Paint(List<UiItem> ui, RectF area, FloorState floor, Npc boss)
        {
            ui.Add(UiItem.Panel(area, HudStyle.Panel));
            float width = area.Width - 20f;
            ui.Add(TextFit.Line(new RectF(area.X + 10f, area.Y + 2f, width * 0.66f, 21f), boss.Boss.Name, HudStyle.NormalFont,
                HudStyle.Danger));
            ui.Add(TextFit.Line(new RectF(area.X + 10f + width * 0.66f, area.Y + 2f, width * 0.34f, 21f),
                _texts.Fill("hud.boss_health", (int)MathF.Ceiling(boss.Health), (int)MathF.Ceiling(boss.MaxHealth)),
                HudStyle.NormalFont - 1f, HudStyle.Text, UiAlign.Right));
            var bar = new RectF(area.X + 10f, area.Y + 25f, width, 11f);
            ui.Add(UiItem.Bar(bar, boss.HealthFraction, HudStyle.Danger, HudStyle.BarBack));
            foreach (BossPhaseDef phase in boss.Boss.Phases)
            {
                PaintMark(ui, bar, phase.FromHealthFraction, HudStyle.Text);
            }

            for (int i = boss.BossFight.SummonsDone; i < boss.Boss.Summons.Count; i++)
            {
                PaintMark(ui, bar, boss.Boss.Summons[i].AtHealthFraction, HudStyle.Amber);
            }

            string state = StateOf(floor, boss, out Rgba color);
            ui.Add(TextFit.Line(new RectF(area.X + 10f, area.Y + 38f, width, 17f), state, HudStyle.SmallFont, color, UiAlign.Center));
        }

        private static void PaintMark(List<UiItem> ui, RectF bar, float fraction, Rgba color)
        {
            if (fraction > 0f && fraction < 1f)
            {
                ui.Add(UiItem.Panel(new RectF(bar.X + bar.Width * fraction - 1f, bar.Y - 2f, 2f, bar.Height + 4f), color));
            }
        }

        private string StateOf(FloorState floor, Npc boss, out Rgba color)
        {
            float stunned = MathF.Max(boss.Status.Left(StatusKind.Stunned), boss.Status.Left(StatusKind.Frozen));
            if (stunned > 0f)
            {
                color = new Rgba(210, 170, 255);
                return _texts.Fill("hud.boss_stunned", (int)MathF.Ceiling(stunned));
            }

            int guards = HudPreview.GuardsOf(floor, boss);
            if (guards > 0)
            {
                color = new Rgba(140, 190, 255);
                return _texts.Fill("hud.boss_guarded", guards);
            }

            switch (boss.BossFight.Step)
            {
                case BossStep.Announce:
                case BossStep.Execute:
                    color = new Rgba(255, 180, 110);
                    return _texts.Get("hud.boss_attacks");
                case BossStep.Recover:
                    color = new Rgba(140, 255, 180);
                    return _texts.Fill("hud.boss_rests", (int)MathF.Ceiling(MathF.Max(0f, boss.BossFight.StepLeft)));
                default:
                    color = HudStyle.Dim;
                    return _texts.Get("hud.boss_comes");
            }
        }
    }
}
