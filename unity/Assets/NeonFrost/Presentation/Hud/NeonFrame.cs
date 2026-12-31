using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet Kästen im Stil der Vorlage: dunkle Fläche, feiner Rahmen, leuchtende Ecken. Alles aus schmalen Flächen, damit
    /// der Rahmen in jeder Größe gleich fein bleibt.
    /// </summary>
    internal static class NeonFrame
    {
        private const float CornerLength = 12f;
        private const float CornerWidth = 2f;
        private const float LineAlpha = 0.34f;
        private const float RuleHeight = 2f;

        private static Rgba Fill => new Rgba(9, 12, 26, 246);

        /// <summary>Kasten eines Menüs: Fläche, Lichtschein von oben, Rahmen und vier Ecken.</summary>
        public static void Box(List<UiItem> ui, HudIcons icons, RectF area, Rgba accent)
        {
            ui.Add(UiItem.Panel(area, Fill));
            ui.Add(UiItem.Sprite(new RectF(area.X, area.Y, area.Width, area.Height * 0.6f), icons.Shine, accent.Faded(0.08f)));
            Border(ui, area, accent);
            Corner(ui, area.X, area.Y, 1f, 1f, accent);
            Corner(ui, area.Right, area.Y, -1f, 1f, accent);
            Corner(ui, area.X, area.Bottom, 1f, -1f, accent);
            Corner(ui, area.Right, area.Bottom, -1f, -1f, accent);
        }

        /// <summary>Kasten im Spiel: durchscheinend und mit wenigen Teilen, weil er in jedem Bild steht.</summary>
        public static void Plate(List<UiItem> ui, RectF area, Rgba accent)
        {
            ui.Add(UiItem.Panel(area, HudStyle.Panel));
            Border(ui, area, accent);
            Corner(ui, area.X, area.Y, 1f, 1f, accent);
            Corner(ui, area.Right, area.Bottom, -1f, -1f, accent);
        }

        /// <summary>Nur der feine Rahmen, einen Pixel stark.</summary>
        public static void Border(List<UiItem> ui, RectF area, Rgba accent)
        {
            Rgba line = accent.Faded(LineAlpha);
            ui.Add(UiItem.Panel(new RectF(area.X, area.Y, area.Width, 1f), line));
            ui.Add(UiItem.Panel(new RectF(area.X, area.Bottom - 1f, area.Width, 1f), line));
            ui.Add(UiItem.Panel(new RectF(area.X, area.Y + 1f, 1f, area.Height - 2f), line));
            ui.Add(UiItem.Panel(new RectF(area.Right - 1f, area.Y + 1f, 1f, area.Height - 2f), line));
        }

        /// <summary>Strich unter einer Überschrift, links blaugrün, rechts pink wie das Logo.</summary>
        public static void Rule(List<UiItem> ui, Vec2 center, float width)
        {
            float half = width * 0.5f;
            ui.Add(UiItem.Panel(new RectF(center.X - half, center.Y, half, RuleHeight), HudStyle.OfBrother(0).Faded(0.7f)));
            ui.Add(UiItem.Panel(new RectF(center.X, center.Y, half, RuleHeight), HudStyle.OfBrother(1).Faded(0.7f)));
        }

        /// <summary>Überschrift eines Abschnitts mit feiner Linie dahinter.</summary>
        public static void Section(List<UiItem> ui, RectF line, string title, Rgba color)
        {
            const float size = HudStyle.SmallFont;
            float width = TextFit.Width(title, size);
            ui.Add(TextFit.Line(line, title, size, color));
            ui.Add(UiItem.Panel(new RectF(line.X + width + 8f, line.Center.Y, line.Width - width - 8f, 1f), color.Faded(LineAlpha)));
        }

        // right und down sind 1 oder -1 und zeigen in den Kasten hinein.
        private static void Corner(List<UiItem> ui, float x, float y, float right, float down, Rgba accent)
        {
            ui.Add(UiItem.Panel(Inward(x, y, right * CornerLength, down * CornerWidth), accent));
            ui.Add(UiItem.Panel(Inward(x, y + down * CornerWidth, right * CornerWidth, down * (CornerLength - CornerWidth)), accent));
        }

        private static RectF Inward(float x, float y, float width, float height)
        {
            return new RectF(width < 0f ? x + width : x, height < 0f ? y + height : y, System.MathF.Abs(width), System.MathF.Abs(height));
        }
    }
}
