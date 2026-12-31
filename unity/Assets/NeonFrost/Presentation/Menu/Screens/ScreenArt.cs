using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeichnet, was mehrere Bildschirme gleich haben: Hintergrund, Überschrift, Fußzeile.</summary>
    internal static class ScreenArt
    {
        public const float TitleFont = 34f;

        public static RectF Whole => new RectF(0f, 0f, ViewPlan.LogicalWidth, ViewPlan.LogicalHeight);

        /// <summary>Skyline der Stadt, abgedunkelt.</summary>
        public static void Backdrop(List<UiItem> ui, HudIcons icons, byte darkness)
        {
            ui.Add(UiItem.Sprite(Whole, icons.Skyline, Rgba.White));
            ui.Add(UiItem.Panel(Whole, new Rgba(6, 8, 20, darkness)));
        }

        /// <summary>Dunkler Schleier über dem stehenden Spielbild.</summary>
        public static void Veil(List<UiItem> ui)
        {
            ui.Add(UiItem.Panel(Whole, new Rgba(6, 8, 20, 205)));
        }

        public static void Title(List<UiItem> ui, string text)
        {
            ui.Add(TextFit.Line(new RectF(60f, 28f, ViewPlan.LogicalWidth - 120f, 48f), text, TitleFont, HudStyle.Cyan, UiAlign.Center));
        }

        public static void Footer(List<UiItem> ui, string text, Rgba color)
        {
            ui.Add(UiItem.Panel(new RectF(0f, 672f, ViewPlan.LogicalWidth, 36f), new Rgba(8, 10, 22, 170)));
            ui.Add(TextFit.Line(new RectF(60f, 676f, ViewPlan.LogicalWidth - 120f, 28f), text, HudStyle.NormalFont, color,
                UiAlign.Center));
        }
    }
}
