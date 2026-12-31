using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeichnet, was mehrere Bildschirme gleich haben: Hintergrund, Überschrift, Fußzeile.</summary>
    internal static class ScreenArt
    {
        public const float TitleFont = 38f;

        public static RectF Whole => new RectF(0f, 0f, ViewPlan.LogicalWidth, ViewPlan.LogicalHeight);

        /// <summary>Die verschneite Stadt bei Nacht, abgedunkelt.</summary>
        public static void Backdrop(List<UiItem> ui, ScreenServices services, byte darkness)
        {
            services.City.PaintNight(ui, services.Seconds, darkness);
        }

        /// <summary>Dunkler Schleier über dem stehenden Spielbild.</summary>
        public static void Veil(List<UiItem> ui)
        {
            ui.Add(UiItem.Panel(Whole, new Rgba(6, 8, 20, 205)));
        }

        /// <summary>Übliche Menüliste mit Auswahlband und Pfeilen.</summary>
        public static MenuModelStyle Style(ScreenServices services)
        {
            return Style(services, HudStyle.Cyan);
        }

        public static MenuModelStyle Style(ScreenServices services, Rgba accent)
        {
            return new MenuModelStyle { Icons = services.Icons, Marker = accent };
        }

        /// <summary>"Esc / B zurück" für die Fußzeile.</summary>
        public static string BackHint(ScreenServices services)
        {
            return services.Texts.Fill("menu.profile_back", "key", Both(services, GameKey.Escape, PadButtons.B));
        }

        /// <summary>Womit ein Gespräch weitergeht und womit man es überspringt.</summary>
        public static string SkipHint(ScreenServices services)
        {
            return services.Texts.Fill("menu.rest_skip", "key", Both(services, GameKey.Enter, PadButtons.A), "other",
                Both(services, GameKey.Escape, PadButtons.B));
        }

        /// <summary>"Enter / A": die Tasten zum Bestätigen auf Tastatur und Gamepad.</summary>
        public static string ConfirmKeys(ScreenServices services)
        {
            return Both(services, GameKey.Enter, PadButtons.A);
        }

        /// <summary>Schwarze Balken oben und unten wie im Kino, mit feiner Kante.</summary>
        public static void Letterbox(List<UiItem> ui, float height)
        {
            var bar = new Rgba(2, 3, 8, 235);
            float bottom = ViewPlan.LogicalHeight - height;
            ui.Add(UiItem.Panel(new RectF(0f, 0f, ViewPlan.LogicalWidth, height), bar));
            ui.Add(UiItem.Panel(new RectF(0f, bottom, ViewPlan.LogicalWidth, height), bar));
            ui.Add(UiItem.Panel(new RectF(0f, height, ViewPlan.LogicalWidth, 1f), HudStyle.OfBrother(0).Faded(0.35f)));
            ui.Add(UiItem.Panel(new RectF(0f, bottom - 1f, ViewPlan.LogicalWidth, 1f), HudStyle.OfBrother(1).Faded(0.3f)));
        }

        public static void Title(List<UiItem> ui, string text)
        {
            ui.Add(TextFit.Line(new RectF(60f, 18f, ViewPlan.LogicalWidth - 120f, 48f), text, TitleFont, HudStyle.Cyan, UiAlign.Center,
                isBold: true));
            NeonFrame.Rule(ui, new Vec2(ViewPlan.LogicalWidth * 0.5f, 68f), 240f);
        }

        public static void Footer(List<UiItem> ui, string text, Rgba color)
        {
            ui.Add(UiItem.Panel(new RectF(0f, 672f, ViewPlan.LogicalWidth, 36f), new Rgba(3, 5, 12, 215)));
            ui.Add(UiItem.Panel(new RectF(0f, 671f, ViewPlan.LogicalWidth, 1f), HudStyle.Cyan.Faded(0.3f)));
            ui.Add(TextFit.Line(new RectF(60f, 676f, ViewPlan.LogicalWidth - 120f, 28f), text, HudStyle.NormalFont, color,
                UiAlign.Center));
        }

        private static string Both(ScreenServices services, GameKey key, PadButtons button)
        {
            return services.Keys.Of(InputSource.Of(key)) + " / " + services.Keys.Of(InputSource.Of(button));
        }
    }
}
