using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet die Meldung in der Mitte und das Schild zu Beginn einer Ebene. Beide geben ihre Fläche zurück, damit
    /// HudPainter sie durchsichtig macht, sobald etwas Wichtiges darunter liegt.
    /// </summary>
    internal sealed class ToastPainter
    {
        private const float BannerFadeSeconds = 0.5f;
        private const float Padding = 12f;

        // Kleiner wird eine einzeilige Meldung nicht; dann bricht sie lieber um.
        private const float SmallestLine = 14f;

        private readonly UiTexts _texts;
        private readonly TextBlock _block = new TextBlock();

        public ToastPainter(UiTexts texts)
        {
            _texts = texts;
        }

        public RectF Paint(List<UiItem> ui, ToastQueue toasts)
        {
            RectF field = HudLayout.Toast;
            string text = toasts.Current;
            if (text == null)
            {
                return field;
            }

            const float wanted = HudStyle.NormalFont + 2f;
            Rgba color = toasts.CurrentImportance >= 2 ? HudStyle.Amber : HudStyle.Text;
            float inner = field.Width - Padding * 2f;
            if (TextFit.Width(text, SmallestLine) <= inner)
            {
                float width = Math.Min(field.Width, TextFit.Width(text, wanted) + 32f);
                RectF area = RectF.FromCenter(field.Center, width, field.Height);
                NeonFrame.Plate(ui, area, color);
                ui.Add(TextFit.Line(new RectF(area.X + Padding, area.Y, area.Width - Padding * 2f, area.Height), text, wanted, color,
                    UiAlign.Center));
                return area;
            }

            var tall = new RectF(field.X, field.Y, field.Width, _block.Fit(text, inner, SmallestLine) + 10f);
            NeonFrame.Plate(ui, tall, color);
            _block.PaintFitted(ui, new RectF(tall.X + Padding, tall.Y + 5f, inner, tall.Height), color, UiAlign.Center);
            return tall;
        }

        /// <param name="left">Restzeit in Sekunden; zuletzt verblasst das Schild.</param>
        public RectF PaintBanner(List<UiItem> ui, FloorState floor, float left)
        {
            float strength = MathUtil.Clamp01(left / BannerFadeSeconds);
            RectF area = HudLayout.Banner(HasBoss(floor));
            int from = ui.Count;
            NeonFrame.Plate(ui, area, HudStyle.Cyan);
            HudStyle.Fade(ui, from, strength);
            ui.Add(TextFit.Line(new RectF(area.X, area.Y, area.Width, 40f),
                _texts.Fill("hud.floor_banner", "n", _texts.Number(floor.Number), "name", floor.Def.Name), 28f,
                HudStyle.Cyan.Faded(strength), UiAlign.Center, isBold: true));
            ui.Add(TextFit.Line(new RectF(area.X, area.Y + 40f, area.Width, 26f), PlaceOf(floor), HudStyle.NormalFont,
                HudStyle.Dim.Faded(strength), UiAlign.Center));
            return area;
        }

        // Winter ist der Alltag dieser Stadt; nur die anderen Jahreszeiten nennt das Schild beim Namen.
        private string PlaceOf(FloorState floor)
        {
            return floor.Season == Season.Winter
                ? floor.Def.DistrictName
                : _texts.Fill("hud.district_" + floor.Season.ToString().ToLowerInvariant(), "name", floor.Def.DistrictName);
        }

        private static bool HasBoss(FloorState floor)
        {
            foreach (Npc npc in floor.Npcs)
            {
                if (npc.IsBoss)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
