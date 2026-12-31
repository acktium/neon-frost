using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet, was beide Brüder angeht: einen offenen Auftrag oder den Weg zum Aufzug, Credits, Klon-Chips, Fahndung,
    /// Alarm. Die Leiste des Bosses zeichnet BossPanel.
    /// </summary>
    public sealed class RunPanel
    {
        // Eine Kachel (48 px) gilt in allen Texten als ein Meter.
        private const float PxPerMeter = 48f;
        private const float TitleHeight = 32f;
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
        /// Oben links: genau ein Auftrag mit Entfernung und Lohn; ist der Aufzug offen, ersetzt ihn "Zum Aufzug!" und worauf
        /// er noch wartet.
        /// </summary>
        public void PaintObjective(List<UiItem> ui, RectF area, FloorState floor)
        {
            bool isOpen = floor.Elevator.IsOpen;
            Objective objective = isOpen ? null : FirstOpen(floor, out int _);
            if (!isOpen && objective == null)
            {
                return;
            }

            bool hasCount = objective != null && objective.State.Total > 1;
            float countWidth = hasCount ? 80f : 0f;
            ui.Add(UiItem.Panel(area, HudStyle.Panel));
            ui.Add(UiItem.Sprite(new RectF(area.X + 6f, area.Y + 5f, 24f, 24f), isOpen ? _icons.Exit : _icons.Objective, Rgba.White));
            ui.Add(TextFit.Line(new RectF(area.X + 38f, area.Y, area.Width - 48f, TitleHeight),
                isOpen ? _texts.Get("hud.to_elevator") : TitleOf(floor), HudStyle.NormalFont, isOpen ? HudStyle.Good : HudStyle.Text));
            if (hasCount)
            {
                ui.Add(TextFit.Line(new RectF(area.Right - countWidth, area.Y + TitleHeight - 2f, countWidth - 10f, 20f),
                    _texts.Fill("hud.objective_count", objective.State.Progress, objective.State.Total), HudStyle.SmallFont,
                    HudStyle.Amber, UiAlign.Right));
            }

            string detail = isOpen ? ElevatorDetail(floor) : ObjectiveDetail(floor, objective);
            ui.Add(TextFit.Line(new RectF(area.X + 38f, area.Y + TitleHeight - 2f, area.Width - 48f - countWidth, 20f), detail,
                HudStyle.SmallFont, HudStyle.Dim));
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
            ui.Add(UiItem.Panel(new RectF(area.X, area.Y, area.Width, hasSecondLine ? area.Height : 30f), HudStyle.Panel));
            ui.Add(UiItem.Sprite(new RectF(area.X + 6f, area.Y + 3f, 24f, 24f), _icons.Credits, Rgba.White));
            ui.Add(UiItem.Text(new RectF(area.X + 34f, area.Y, 80f, 30f), _texts.Number(run.Credits), HudStyle.NormalFont, HudStyle.Amber));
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
                    UiAlign.Right));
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

        private static Objective FirstOpen(FloorState floor, out int open)
        {
            Objective first = null;
            open = 0;
            foreach (Objective objective in floor.Objectives)
            {
                if (!objective.IsResolved)
                {
                    first = first ?? objective;
                    open++;
                }
            }

            return first;
        }

        private string TitleOf(FloorState floor)
        {
            Objective first = FirstOpen(floor, out int open);
            string title = first.Title.Length > 0 ? first.Title : first.Def.Name;
            return open > 1 ? _texts.Fill("hud.objective_more", "text", title, "n", _texts.Number(open - 1)) : title;
        }
    }
}
