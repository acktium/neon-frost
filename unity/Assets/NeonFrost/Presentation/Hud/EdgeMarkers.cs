using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeigt am Rand jeder Ansicht, wohin es geht: zum offenen Aufzug, sonst zum nächsten Auftragsziel, und zum Bruder,
    /// der nicht zu sehen ist; dazu, wo eine angekündigte Streife auftaucht. Mit Entfernung in Metern.
    /// </summary>
    public sealed class EdgeMarkers
    {
        // Eine Kachel (48 px) gilt in allen Texten als ein Meter.
        private const float PxPerMeter = 48f;
        private const float IconSize = 24f;
        private const float LabelWidth = 56f;
        private const float LabelHeight = 16f;

        private readonly UiTexts _texts;
        private readonly HudIcons _icons;
        private RectF _taken;

        public EdgeMarkers(UiTexts texts, HudIcons icons)
        {
            _texts = texts;
            _icons = icons;
        }

        /// <param name="taken">Fläche der Karte; Marker rücken davor.</param>
        public void Paint(List<UiItem> ui, FramePlan plan, FloorState floor, RectF taken)
        {
            _taken = taken;
            for (int i = 0; i < plan.ViewCount; i++)
            {
                ViewPlan view = plan.View(i);
                Player self = view.Brother == ViewPlan.BothBrothers ? null : floor.PlayerOf((BrotherId)view.Brother);
                Vec2 from = self != null ? self.Pos : view.Center;
                if (TryGoal(plan, floor, from, out Vec2 goal))
                {
                    PaintOne(ui, view, from, goal, floor.Elevator.IsOpen ? _icons.Exit : _icons.Objective,
                        floor.Elevator.IsOpen ? HudStyle.Good : HudStyle.Amber);
                }

                if (floor.Police.IsPatrolComing)
                {
                    PaintOne(ui, view, from, floor.Police.PatrolPos, _icons.StarOn, HudStyle.Danger);
                }

                foreach (Player player in floor.Players)
                {
                    if (player != self)
                    {
                        SpriteRef icon = player.IsDowned ? _icons.Downed
                            : player.Brother == BrotherId.Big ? _icons.FirstBrother : _icons.SecondBrother;
                        PaintOne(ui, view, from, player.Pos, icon, HudStyle.OfBrother((int)player.Brother));
                    }
                }
            }
        }

        /// <summary>Fläche, auf deren Rand Marker stehen: innerhalb der Ansicht, frei von den festen Anzeigen.</summary>
        internal static RectF RingOf(ViewPlan view)
        {
            RectF area = view.LogicalRect;
            float side = LabelWidth * 0.5f + 6f;
            float top = area.Top <= 0f ? 112f : 30f;
            float bottom = HudLayout.PanelHeight + HudLayout.LineHeight + HudStyle.Margin * 2f + 16f;
            return new RectF(area.X + side, area.Y + top, area.Width - side * 2f, MathF.Max(20f, area.Height - top - bottom));
        }

        /// <summary>Schnitt der Linie von der Mitte der Fläche zum Ziel mit deren Rand.</summary>
        internal static Vec2 OnEdge(RectF ring, Vec2 toward)
        {
            Vec2 center = ring.Center;
            Vec2 way = toward - center;
            float scaleX = way.X == 0f ? float.MaxValue : ring.Width * 0.5f / MathF.Abs(way.X);
            float scaleY = way.Y == 0f ? float.MaxValue : ring.Height * 0.5f / MathF.Abs(way.Y);
            return center + way * MathF.Min(1f, MathF.Min(scaleX, scaleY));
        }

        private static bool TryGoal(FramePlan plan, FloorState floor, Vec2 from, out Vec2 goal)
        {
            goal = floor.Elevator.Pos;
            if (floor.Elevator.IsOpen)
            {
                return true;
            }

            float best = float.MaxValue;
            foreach (Objective objective in floor.Objectives)
            {
                for (int i = 0; i < objective.Targets.Count && !objective.IsResolved; i++)
                {
                    if (HudBlockers.TryLocate(floor, objective.Targets[i], out Vec2 pos) && Vec2.DistanceSquared(from, pos) < best)
                    {
                        best = Vec2.DistanceSquared(from, pos);
                        goal = plan.PlaceToShow(floor, objective.Targets[i], pos);
                    }
                }
            }

            return best < float.MaxValue;
        }

        private void PaintOne(List<UiItem> ui, ViewPlan view, Vec2 from, Vec2 target, SpriteRef icon, Rgba color)
        {
            if (HudLayout.IsVisible(view, target))
            {
                return;
            }

            Vec2 at = OnEdge(RingOf(view), view.WorldToLogical(target));
            RectF whole = RectF.FromCenter(new Vec2(at.X, at.Y + LabelHeight * 0.5f), LabelWidth, IconSize + LabelHeight);
            if (whole.Overlaps(_taken))
            {
                // Links neben die Karte; passt das nicht mehr in diese Ansicht, darunter.
                float left = _taken.Left - LabelWidth * 0.5f - 4f;
                at = left - LabelWidth * 0.5f >= view.LogicalRect.Left
                    ? new Vec2(left, at.Y) : new Vec2(at.X, _taken.Bottom + IconSize * 0.5f + 4f);
            }

            int meters = (int)MathF.Round(Vec2.Distance(from, target) / PxPerMeter);
            ui.Add(UiItem.Sprite(RectF.FromCenter(at, IconSize, IconSize), icon, Rgba.White));
            var label = new RectF(at.X - LabelWidth * 0.5f, at.Y + IconSize * 0.5f, LabelWidth, LabelHeight);

            // Dunkler Grund, damit die Zahl auch über hellem Schnee zu lesen ist.
            string distance = _texts.Fill("hud.meters", meters);
            float width = TextFit.Width(distance, HudStyle.SmallFont) + 8f;
            ui.Add(UiItem.Panel(RectF.FromCenter(label.Center, width, LabelHeight), HudStyle.Panel.Faded(0.5f)));
            ui.Add(UiItem.Text(label, distance, HudStyle.SmallFont, color, UiAlign.Center));
        }
    }
}
