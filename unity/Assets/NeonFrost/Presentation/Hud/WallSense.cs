using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Umrandet die Feinde, die ein Netzläufer durch Wände spürt. Im geteilten Bild sieht sie nur seine Hälfte, im
    /// gemeinsamen sehen sie beide.
    /// </summary>
    public sealed class WallSense
    {
        private const float WidthPx = 14f;
        private const float HeightPx = 30f;
        private const float BodyRisePx = 19f;
        private const float LinePx = 1.5f;

        private static readonly Rgba FrameColor = new Rgba(255, 70, 110);

        public void Paint(List<UiItem> ui, ViewPlan view, in HudInput input, HudBlockers blockers)
        {
            foreach (Player player in input.Floor.Players)
            {
                if (view.Brother != ViewPlan.BothBrothers && view.Brother != (int)player.Brother)
                {
                    continue;
                }

                foreach (Npc npc in input.Floor.Npcs)
                {
                    if (Preview.SensesThroughWall(input.Session, player, npc))
                    {
                        PaintFrame(ui, view, blockers, npc.Pos);
                    }
                }
            }
        }

        private static void PaintFrame(List<UiItem> ui, ViewPlan view, HudBlockers blockers, Vec2 feet)
        {
            Vec2 center = view.WorldToLogical(new Vec2(feet.X, feet.Y - BodyRisePx));
            RectF box = RectF.FromCenter(center, WidthPx * view.Zoom, HeightPx * view.Zoom);
            Line(ui, view, blockers, new RectF(box.X, box.Y, box.Width, LinePx));
            Line(ui, view, blockers, new RectF(box.X, box.Bottom - LinePx, box.Width, LinePx));
            Line(ui, view, blockers, new RectF(box.X, box.Y, LinePx, box.Height));
            Line(ui, view, blockers, new RectF(box.Right - LinePx, box.Y, LinePx, box.Height));
        }

        private static void Line(List<UiItem> ui, ViewPlan view, HudBlockers blockers, RectF rect)
        {
            WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(rect, FrameColor));
        }
    }
}
