using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet, was beide Brüder angeht: offene Aufträge oder den Weg zum Aufzug, Credits, Klon-Chips, Fahndung,
    /// Alarm. Die Leiste des Bosses zeichnet BossPanel.
    /// </summary>
    public sealed class RunPanel
    {
        // Eine Kachel (48 px) gilt in allen Texten als ein Meter.
        private const float PxPerMeter = 48f;
        private const float TextLeft = 36f;
        private const int MaxStars = 3;
        private const float StarSize = 16f;

        private readonly UiTexts _texts;
        private readonly HudIcons _icons;

        public RunPanel(UiTexts texts, HudIcons icons)
        {
            _texts = texts;
            _icons = icons;
        }

        /// <summary>
        /// Oben links: alle offenen Aufträge kurz mit Entfernung und Lohn, darunter, was der Aufzug noch braucht. Ist er offen,
        /// steht dort nur noch "Zum Aufzug!". Gibt die belegte Fläche zurück.
        /// </summary>
        public RectF PaintObjectives(List<UiItem> ui, FloorState floor)
        {
            if (floor.Elevator.IsOpen)
            {
                return PaintWayOut(ui, floor);
            }

            int open = CountOpen(floor);
            RectF area = HudLayout.ObjectiveOf(open);
            if (open == 0)
            {
                return area;
            }

            NeonFrame.Plate(ui, area, HudStyle.Amber);
            int row = 0;
            foreach (Objective objective in floor.Objectives)
            {
                RectF place = HudLayout.ObjectiveRow(area, row);
                if (!objective.IsResolved && place.Bottom < area.Bottom)
                {
                    PaintRow(ui, place, floor, objective);
                    row++;
                }
            }

            string sign = open == 1 ? _texts.Get("hud.elevator_closed_one") : _texts.Fill("hud.elevator_closed", open);
            ui.Add(UiItem.Panel(new RectF(area.X + 10f, area.Bottom - 27f, area.Width - 20f, 1f), HudStyle.Dim.Faded(0.3f)));
            ui.Add(UiItem.Sprite(new RectF(area.X + 11f, area.Bottom - 21f, 14f, 16f), _icons.Lock, HudStyle.Dim));
            ui.Add(TextFit.Line(new RectF(area.X + TextLeft, area.Bottom - 24f, area.Width - TextLeft - 10f, 21f), sign,
                HudStyle.SmallFont, HudStyle.Dim, isBold: true));
            return area;
        }

        private RectF PaintWayOut(List<UiItem> ui, FloorState floor)
        {
            RectF full = HudLayout.ObjectiveOf(1);
            var area = new RectF(full.X, full.Y, full.Width, 52f);
            NeonFrame.Plate(ui, area, HudStyle.Good);
            ui.Add(UiItem.Sprite(new RectF(area.X + 6f, area.Y + 5f, 24f, 24f), _icons.Exit, Rgba.White));
            var line = new RectF(area.X + TextLeft, area.Y + 3f, area.Width - TextLeft - 10f, 26f);
            ui.Add(TextFit.Line(line, _texts.Get("hud.to_elevator"), HudStyle.NormalFont + 1f, HudStyle.Good, isBold: true));
            ui.Add(TextFit.Line(new RectF(line.X, area.Y + 27f, line.Width, 20f), ElevatorDetail(floor), HudStyle.SmallFont,
                HudStyle.Text));
            return area;
        }

        private void PaintRow(List<UiItem> ui, RectF row, FloorState floor, Objective objective)
        {
            float countWidth = objective.State.Total > 1 ? 58f : 0f;
            string title = objective.Title.Length > 0 ? objective.Title : objective.Def.Name;
            ui.Add(UiItem.Sprite(new RectF(row.X + 6f, row.Y + 7f, 24f, 24f), _icons.Objective, Rgba.White));
            ui.Add(TextFit.Line(new RectF(row.X + TextLeft, row.Y + 3f, row.Width - TextLeft - 8f, 20f), title,
                HudStyle.SmallFont + 2f, HudStyle.Text));
            ui.Add(TextFit.Line(new RectF(row.X + TextLeft, row.Y + 21f, row.Width - TextLeft - 8f - countWidth, 17f),
                ObjectiveDetail(floor, objective), HudStyle.SmallFont, HudStyle.Dim));
            if (countWidth > 0f)
            {
                ui.Add(TextFit.Line(new RectF(row.Right - countWidth - 8f, row.Y + 21f, countWidth, 17f),
                    _texts.Fill("hud.objective_count", objective.State.Progress, objective.State.Total), HudStyle.SmallFont,
                    HudStyle.Amber, UiAlign.Right, isBold: true));
            }
        }

        /// <summary>
        /// Oben rechts: Credits und Klon-Chips, darunter nur bei Bedarf Alarm und Fahndung. Neben den Sternen steht, wann die
        /// Fahndung abläuft, oder dass gerade ein Polizist die Brüder sieht; dann läuft sie nicht ab.
        /// </summary>
        public void PaintRun(List<UiItem> ui, RectF area, GameSession session)
        {
            FloorState floor = session.Floor;
            RunState run = session.Run;
            bool hasSecondLine = floor.Alarm.IsActive || run.Wanted.Stars > 0;
            NeonFrame.Plate(ui, new RectF(area.X, area.Y, area.Width, hasSecondLine ? area.Height : 30f),
                floor.Alarm.IsActive ? HudStyle.Danger : HudStyle.Cyan);
            ui.Add(UiItem.Sprite(new RectF(area.X + 6f, area.Y + 3f, 24f, 24f), _icons.Credits, Rgba.White));
            ui.Add(UiItem.Text(new RectF(area.X + 34f, area.Y, 80f, 30f), _texts.Number(run.Credits), HudStyle.NormalFont, HudStyle.Amber,
                isBold: true));
            ui.Add(TextFit.Line(new RectF(area.X + 110f, area.Y, area.Width - 118f, 30f), _texts.Fill("hud.chips", run.Chips),
                HudStyle.NormalFont - 1f, run.Chips > 0 ? HudStyle.Text : HudStyle.Danger, UiAlign.Right));
            float top = area.Y + 32f;
            if (run.Wanted.Stars > 0)
            {
                bool isSeen = HudPreview.IsSeenByPolice(session);
                PaintStars(ui, area.X + 8f, top, run.Wanted.Stars);
                ui.Add(TextFit.Line(new RectF(area.X + 70f, top, 70f, 22f),
                    isSeen ? _texts.Get("wanted.seen") : _texts.Fill("wanted.chase", (int)MathF.Ceiling(run.Wanted.ChaseLeft)),
                    HudStyle.SmallFont, isSeen ? HudStyle.Danger : HudStyle.Dim));
            }

            if (floor.Alarm.IsActive)
            {
                string alarm = _texts.Fill("hud.alarm", (int)MathF.Ceiling(floor.Alarm.Left));
                ui.Add(TextFit.Line(new RectF(area.X + 144f, top, area.Width - 152f, 22f), alarm, HudStyle.NormalFont, HudStyle.Danger,
                    UiAlign.Right, isBold: true));
            }
        }

        /// <summary>Wacher Boss dieser Ebene oder null.</summary>
        public static Npc FindBoss(FloorState floor)
        {
            foreach (Npc npc in floor.Npcs)
            {
                if (npc.IsBoss && npc.IsStanding && npc.BossFight != null && npc.BossFight.IsAwake)
                {
                    return npc;
                }
            }

            return null;
        }

        private void PaintStars(List<UiItem> ui, float left, float top, int stars)
        {
            for (int i = 0; i < MaxStars; i++)
            {
                ui.Add(UiItem.Sprite(new RectF(left + i * (StarSize + 3f), top + 2f, StarSize, StarSize),
                    i < stars ? _icons.StarOn : _icons.StarOff, Rgba.White));
            }
        }

        private static Player NearestStanding(FloorState floor, Vec2 pos)
        {
            Player nearest = null;
            foreach (Player player in floor.Players)
            {
                bool isNearer = nearest == null || Vec2.DistanceSquared(player.Pos, pos) < Vec2.DistanceSquared(nearest.Pos, pos);
                nearest = !player.IsDowned && isNearer ? player : nearest;
            }

            return nearest;
        }

        private static int MetersTo(FloorState floor, Vec2 pos)
        {
            Player player = NearestStanding(floor, pos);
            return player == null ? 0 : (int)MathF.Round(Vec2.Distance(player.Pos, pos) / PxPerMeter);
        }

        private string ElevatorDetail(FloorState floor)
        {
            return ElevatorSign.WaitText(_texts, HudPreview.Elevator(floor))
                ?? _texts.Fill("hud.distance", MetersTo(floor, floor.Elevator.Pos));
        }

        private string ObjectiveDetail(FloorState floor, Objective objective)
        {
            int meters = int.MaxValue;
            for (int i = 0; i < objective.Targets.Count; i++)
            {
                if (HudBlockers.TryLocate(floor, objective.Targets[i], out Vec2 pos))
                {
                    meters = Math.Min(meters, MetersTo(floor, pos));
                }
            }

            int reward = HudPreview.RewardOf(floor, objective);
            return meters == int.MaxValue
                ? _texts.Fill("hud.reward", reward)
                : _texts.Fill("hud.distance_reward", meters, reward);
        }

        private static int CountOpen(FloorState floor)
        {
            int open = 0;
            foreach (Objective objective in floor.Objectives)
            {
                open += objective.IsResolved ? 0 : 1;
            }

            return open;
        }
    }
}
