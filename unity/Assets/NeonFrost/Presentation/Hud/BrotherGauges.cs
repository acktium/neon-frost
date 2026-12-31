using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet dünne Balken über einem Bruder, dort wo man hinsieht: Nachladen, darüber Ladung, Hitze oder die Sperre nach
    /// einer Überhitzung. Nur solange etwas läuft und nie über einem Liegenden.
    /// </summary>
    public sealed class BrotherGauges
    {
        private static readonly Rgba Frame = new Rgba(10, 12, 20, 220);

        private readonly HudTuning _tuning;

        public BrotherGauges(HudTuning tuning)
        {
            _tuning = tuning;
        }

        public void Paint(List<UiItem> ui, ViewPlan view, in HudInput input, HudBlockers blockers)
        {
            foreach (Player player in input.Floor.Players)
            {
                if (player.IsDowned || !HudLayout.IsVisible(view, player.Pos))
                {
                    continue;
                }

                bool isReloading = player.Weapons.Active != null && player.Weapons.Active.IsReloading;
                if (isReloading)
                {
                    PaintBar(ui, view, blockers, player.Pos, _tuning.ReloadGaugeRisePx, Preview.ReloadFraction(player),
                        new Rgba(255, 205, 95));
                }

                if (TryFind(input.Session, player, _tuning.HeatGaugeFrom, out float fill, out Rgba color))
                {
                    PaintBar(ui, view, blockers, player.Pos, _tuning.ChargeGaugeRisePx, fill, color);
                }
            }
        }

        /// <summary>
        /// Was die Waffe gerade tut, als Anteil und Farbe: Sperre (rot, läuft ab), Ladung (weiß, wenn voll) oder Hitze.
        /// </summary>
        internal static bool TryFind(GameSession session, Player player, float heatFrom, out float fill, out Rgba color)
        {
            fill = HudPreview.HeatLockFraction(session, player);
            color = new Rgba(255, 70, 50);
            if (fill > 0f)
            {
                return true;
            }

            bool isReloading = player.Weapons.Active != null && player.Weapons.Active.IsReloading;
            fill = isReloading ? 0f : HudPreview.ChargeFraction(session, player);
            color = fill >= 1f ? Rgba.White : new Rgba(120, 255, 255);
            if (fill > 0f)
            {
                return true;
            }

            fill = HudPreview.HeatFraction(session, player);
            color = new Rgba(255, 190, 80);
            return fill > heatFrom;
        }

        private void PaintBar(List<UiItem> ui, ViewPlan view, HudBlockers blockers, Vec2 feet, float rise, float fill, Rgba color)
        {
            Vec2 at = view.WorldToLogical(new Vec2(feet.X, feet.Y - rise + _tuning.GaugeHeightPx * 0.5f));
            float width = _tuning.GaugeWidthPx * view.Zoom;
            float height = _tuning.GaugeHeightPx * view.Zoom;
            WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(RectF.FromCenter(at, width + 2f, height + 2f), Frame));
            WorldOverlay.Add(ui, blockers, view.LogicalRect,
                UiItem.Bar(RectF.FromCenter(at, width, height), fill, color, HudStyle.BarBack));
        }
    }
}
