using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Sagt am Aufzug, worauf er wartet: offene Aufträge, der andere Bruder oder die letzten Augenblicke bis zur Abfahrt.
    /// Zu sehen nur, wenn ein Bruder davorsteht.
    /// </summary>
    public sealed class ElevatorSign
    {
        private const float RisePx = 104f;
        private const float Height = 24f;
        private const float BelowPx = 60f;

        private readonly UiTexts _texts;

        public ElevatorSign(UiTexts texts)
        {
            _texts = texts;
        }

        public void Paint(List<UiItem> ui, ViewPlan view, FloorState floor, HudBlockers blockers)
        {
            if (!HudLayout.IsVisible(view, floor.Elevator.Pos))
            {
                return;
            }

            ElevatorPreview elevator = HudPreview.Elevator(floor);
            string text = !elevator.IsSomeoneClose ? null : floor.Elevator.IsOpen ? WaitText(_texts, elevator)
                : _texts.Fill(elevator.OpenJobs == 1 ? "hud.elevator_closed_one" : "hud.elevator_closed", elevator.OpenJobs);
            if (text == null)
            {
                return;
            }

            float width = TextFit.Width(text, HudStyle.NormalFont) + 20f;
            RectF limits = view.LogicalRect;
            Vec2 at = view.WorldToLogical(new Vec2(floor.Elevator.Pos.X, floor.Elevator.Pos.Y - RisePx));
            float left = MathUtil.Clamp(at.X - width * 0.5f, limits.Left + 4f, MathF.Max(limits.Left + 4f, limits.Right - width - 4f));
            var area = new RectF(left, MathF.Max(limits.Top + HudStyle.Margin, at.Y), width, Height);
            if (area.Overlaps(HudLayout.Objective) || area.Overlaps(HudLayout.Run) || area.Overlaps(HudLayout.Toast))
            {
                if (floor.Elevator.IsOpen)
                {
                    return; // Oben links steht dasselbe schon neben dem Auftrag.
                }

                area = new RectF(left, view.WorldToLogical(floor.Elevator.Pos).Y + BelowPx * view.Zoom, width, Height);
            }

            WorldOverlay.Add(ui, blockers, limits, UiItem.Panel(area, HudStyle.Panel));
            WorldOverlay.Add(ui, blockers, limits, UiItem.Text(area, text, HudStyle.NormalFont,
                floor.Elevator.IsOpen ? HudStyle.Good : HudStyle.Amber, UiAlign.Center));
            if (floor.Elevator.IsOpen && elevator.Fraction > 0f)
            {
                WorldOverlay.Add(ui, blockers, limits, UiItem.Bar(new RectF(area.X, area.Bottom, area.Width, 6f), elevator.Fraction,
                    HudStyle.Good, HudStyle.BarBack));
            }
        }

        /// <summary>Worauf der offene Aufzug wartet; null, solange niemand darin steht.</summary>
        internal static string WaitText(UiTexts texts, in ElevatorPreview elevator)
        {
            if (elevator.Inside == 0)
            {
                return null;
            }

            if (elevator.Downed != null)
            {
                return texts.Fill("hud.elevator_downed", "name", texts.Get(HudStyle.NameKey((int)elevator.Downed.Brother)));
            }

            return elevator.Missing != null
                ? texts.Fill("hud.elevator_missing", "name", texts.Get(HudStyle.NameKey((int)elevator.Missing.Brother)))
                : texts.Fill("hud.elevator_leaving", (int)MathF.Ceiling(elevator.SecondsLeft));
        }
    }
}
