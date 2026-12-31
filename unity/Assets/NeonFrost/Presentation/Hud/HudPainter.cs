using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeichnet das ganze HUD einer laufenden Ebene in plan.Ui. Feste Anzeigen werden durchsichtig, sobald ein Bruder, der
    /// offene Aufzug oder ein Ziel darunter liegt; bewegliche weichen aus.
    /// </summary>
    public sealed class HudPainter
    {
        private const float BannerFadeSeconds = 0.5f;

        private readonly UiTexts _texts;
        private readonly HudBlockers _blockers = new HudBlockers();
        private readonly HudMessages _messages;
        private readonly BrotherPanel _brotherPanel;
        private readonly DownedPanel _downedPanel;
        private readonly RunPanel _runPanel;
        private readonly PromptPainter _prompts;
        private readonly EdgeMarkers _markers;
        private readonly SplitLabels _labels;
        private readonly CrosshairPainter _crosshairs;
        private readonly MinimapPainter _minimap = new MinimapPainter();
        private readonly BarkPainter _barks;
        private readonly WorldOverlay _overlay;
        private readonly BossPanel _bossPanel;
        private readonly HudFader[] _panelFaders = { new HudFader(), new HudFader() };
        private readonly HudFader[] _topFaders = { new HudFader(), new HudFader(), new HudFader(), new HudFader(), new HudFader() };
        private readonly HudTuning _tuning;
        private FloorState _floor;
        private float _time;
        private float _bannerLeft;

        public HudPainter(ContentDb content, HudIcons icons, UiTexts texts, KeyNames keys, AppSettings settings)
        {
            _texts = texts;
            _tuning = content.Tuning.Hud;
            _messages = new HudMessages(content, texts, keys);
            _brotherPanel = new BrotherPanel(content, texts, keys, icons);
            _downedPanel = new DownedPanel(texts, keys);
            _runPanel = new RunPanel(texts, icons);
            _prompts = new PromptPainter(texts, keys, new PickupNames(content, texts));
            _markers = new EdgeMarkers(texts, icons);
            _labels = new SplitLabels(texts, _tuning);
            _crosshairs = new CrosshairPainter(icons, settings);
            _barks = new BarkPainter(texts, content.Tuning.Behavior.BarkSeconds, _tuning.WitnessSeconds);
            _overlay = new WorldOverlay(content, texts);
            _bossPanel = new BossPanel(texts);
        }

        /// <summary>Meldungen in der Mitte; andere Teile (Speichern fehlgeschlagen) dürfen hier etwas anstellen.</summary>
        public ToastQueue Toasts => _messages.Toasts;

        /// <summary>Rechnet die Zeit weiter und hängt das HUD an input.Plan.Ui an. Die Ansichten müssen schon feststehen.</summary>
        public void Paint(in HudInput input)
        {
            FloorState floor = input.Floor;
            _blockers.Collect(input.Plan, floor);
            bool isNew = floor != _floor;
            if (isNew)
            {
                StartFloor(floor);
            }

            _time += input.DeltaSeconds;
            _bannerLeft -= input.DeltaSeconds;
            _messages.Read(input);
            _messages.Update(input.DeltaSeconds);
            _messages.Toasts.Update(input.DeltaSeconds, _bannerLeft > 0f);
            for (int i = 0; i < input.Events.Count; i++)
            {
                _barks.Read(input.Events[i]);
            }

            List<UiItem> ui = input.Plan.Ui;
            _overlay.Paint(ui, input, _blockers);
            _barks.Paint(ui, input);
            _labels.Paint(ui, input);
            _markers.Paint(ui, input.Plan, floor, _minimap.AreaOf(floor));
            foreach (Player player in floor.Players)
            {
                _prompts.Paint(ui, player, input, _blockers);
                PaintBrother(ui, player, input, isNew);
            }

            PaintTop(ui, input, isNew);
            foreach (Player player in floor.Players)
            {
                _crosshairs.Paint(ui, player, input);
            }
        }

        private void StartFloor(FloorState floor)
        {
            _floor = floor;
            _bannerLeft = _tuning.BannerSeconds;
            _barks.Clear();
            _overlay.Clear();
            _messages.StartFloor(floor);
        }

        private void PaintBrother(List<UiItem> ui, Player player, in HudInput input, bool isNew)
        {
            int brother = (int)player.Brother;
            RectF area = HudLayout.PanelOf(input.Plan, brother, input.LeftBrother);
            int from = ui.Count;
            if (player.IsDowned)
            {
                _downedPanel.Paint(ui, area, player, input);
            }
            else
            {
                _brotherPanel.Paint(ui, area, player, input, _time);
            }

            string line = _messages.LineOf(brother);
            RectF whole = area;
            if (line != null)
            {
                whole = new RectF(area.X, area.Y - HudLayout.LineHeight - 2f, area.Width, area.Height + HudLayout.LineHeight + 2f);
                var place = new RectF(area.X, area.Y - HudLayout.LineHeight - 2f, area.Width, HudLayout.LineHeight);
                ui.Add(UiItem.Panel(place, HudStyle.Panel));
                ui.Add(TextFit.Line(new RectF(place.X + 8f, place.Y, place.Width - 16f, place.Height), line, HudStyle.NormalFont - 1f,
                    _messages.IsRefusal(brother) ? HudStyle.Amber : HudStyle.Good));
            }

            FadeFrom(ui, from, _panelFaders[brother], whole, input.DeltaSeconds, isNew);
        }

        private void PaintTop(List<UiItem> ui, in HudInput input, bool isNew)
        {
            FloorState floor = input.Floor;
            int from = ui.Count;
            _runPanel.PaintObjective(ui, HudLayout.Objective, floor);
            FadeFrom(ui, from, _topFaders[0], HudLayout.Objective, input.DeltaSeconds, isNew);
            from = ui.Count;
            _runPanel.PaintRun(ui, HudLayout.Run, input.Session);
            FadeFrom(ui, from, _topFaders[1], HudLayout.Run, input.DeltaSeconds, isNew);
            from = ui.Count;
            _minimap.Paint(ui, floor);
            FadeFrom(ui, from, _topFaders[2], _minimap.AreaOf(floor), input.DeltaSeconds, isNew);
            Npc boss = RunPanel.FindBoss(floor);
            if (boss != null)
            {
                from = ui.Count;
                _bossPanel.Paint(ui, HudLayout.Boss, floor, boss);
                FadeFrom(ui, from, _topFaders[3], HudLayout.Boss, input.DeltaSeconds, isNew);
            }

            from = ui.Count;
            if (_bannerLeft > 0f)
            {
                PaintBanner(ui, floor);
            }
            else
            {
                PaintToast(ui);
            }

            FadeFrom(ui, from, _topFaders[4], HudLayout.Toast, input.DeltaSeconds, isNew);
        }

        private void PaintToast(List<UiItem> ui)
        {
            string text = _messages.Toasts.Current;
            if (text == null)
            {
                return;
            }

            int importance = _messages.Toasts.CurrentImportance;
            float width = System.Math.Min(HudLayout.Toast.Width, TextFit.Width(text, HudStyle.NormalFont + 2f) + 32f);
            RectF area = RectF.FromCenter(HudLayout.Toast.Center, width, HudLayout.Toast.Height);
            ui.Add(UiItem.Panel(area, HudStyle.Panel));
            ui.Add(TextFit.Line(new RectF(area.X + 12f, area.Y, area.Width - 24f, area.Height), text, HudStyle.NormalFont + 2f,
                importance >= 2 ? HudStyle.Amber : HudStyle.Text, UiAlign.Center));
        }

        private void PaintBanner(List<UiItem> ui, FloorState floor)
        {
            float strength = MathUtil.Clamp01(_bannerLeft / BannerFadeSeconds);
            RectF area = HudLayout.Toast;
            var title = new RectF(area.X, area.Y, area.Width, 40f);
            ui.Add(UiItem.Panel(new RectF(area.X, area.Y, area.Width, 72f), HudStyle.Panel.Faded(strength)));
            ui.Add(TextFit.Line(title, _texts.Fill("hud.floor_banner", "n", _texts.Number(floor.Number), "name", floor.Def.Name), 28f,
                HudStyle.Cyan.Faded(strength), UiAlign.Center));
            ui.Add(TextFit.Line(new RectF(area.X, area.Y + 40f, area.Width, 26f), floor.Def.DistrictName, HudStyle.NormalFont,
                HudStyle.Dim.Faded(strength), UiAlign.Center));
        }

        private void FadeFrom(List<UiItem> ui, int from, HudFader fader, RectF area, float deltaSeconds, bool isNew)
        {
            bool isCovered = _blockers.IsCovered(area);
            if (isNew)
            {
                fader.Snap(isCovered);
            }

            fader.Update(isCovered, deltaSeconds);
            HudStyle.Fade(ui, from, fader.Alpha);
        }
    }
}
