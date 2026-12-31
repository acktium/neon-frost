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
        private readonly ToastPainter _toastPainter;
        private readonly EntrancePainter _entrance;
        private readonly TextBlock[] _lineBlocks = { new TextBlock(), new TextBlock() };
        private readonly HudFader[] _panelFaders = { new HudFader(), new HudFader() };
        private readonly HudFader[] _topFaders = { new HudFader(), new HudFader(), new HudFader(), new HudFader(), new HudFader() };
        private readonly HudTuning _tuning;
        private readonly UiTexts _texts;
        private FloorState _floor;
        private float _time;
        private float _bannerLeft;

        public HudPainter(ContentDb content, HudIcons icons, UiTexts texts, KeyNames keys, AppSettings settings)
        {
            _tuning = content.Tuning.Hud;
            _texts = texts;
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
            _toastPainter = new ToastPainter(texts);
            _entrance = new EntrancePainter(content, texts);
        }

        /// <summary>Meldungen in der Mitte; andere Teile (Speichern fehlgeschlagen) dürfen hier etwas anstellen.</summary>
        public ToastQueue Toasts => _messages.Toasts;

        /// <summary>Kurze Zeilen über den Kästen der Brüder.</summary>
        public BrotherLines Lines => _messages.Lines;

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

            // Nie zwei Schilder zugleich: Ein Auftritt beendet das Ebenen-Schild, Meldungen warten so lange.
            bool isEntrance = floor.Entrance.IsActive;
            _bannerLeft = isEntrance ? 0f : _bannerLeft;
            _messages.Read(input);
            _messages.Update(input.DeltaSeconds);
            _messages.Toasts.Update(input.DeltaSeconds, _bannerLeft > 0f || isEntrance);
            for (int i = 0; i < input.Events.Count; i++)
            {
                _barks.Read(input.Events[i]);
            }

            List<UiItem> ui = input.Plan.Ui;
            _overlay.Paint(ui, input, _blockers);
            _barks.Paint(ui, input);
            _labels.Paint(ui, input);
            _markers.Paint(ui, input.Plan, floor, _minimap.AreaOf(floor));
            _prompts.Begin();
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
            _entrance.Clear();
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

            float lineHeight = PaintLine(ui, area, brother);
            var whole = new RectF(area.X, area.Y - lineHeight, area.Width, area.Height + lineHeight);
            FadeFrom(ui, from, _panelFaders[brother], whole, input.DeltaSeconds, isNew);
        }

        // Kurzes steht in einer Zeile, eine Beschreibung bricht um und wächst nach oben. Ergebnis: Höhe samt Abstand.
        private float PaintLine(List<UiItem> ui, RectF panel, int brother)
        {
            string line = _messages.Lines.TextOf(brother);
            if (line == null)
            {
                return 0f;
            }

            Rgba color = _messages.Lines.IsRefusal(brother) ? HudStyle.Amber : HudStyle.Good;
            float width = panel.Width - 16f;
            bool isShort = TextFit.Width(line, TextFit.MinFontSize) <= width;
            float height = isShort ? HudLayout.LineHeight : _lineBlocks[brother].Fit(line, width, HudStyle.SmallFont) + 6f;
            var place = new RectF(panel.X, panel.Y - height - 2f, panel.Width, height);
            ui.Add(UiItem.Panel(place, HudStyle.Panel));
            ui.Add(UiItem.Panel(new RectF(place.X, place.Y, 3f, place.Height), color));
            var inner = new RectF(place.X + 8f, place.Y, width, height);
            if (isShort)
            {
                ui.Add(TextFit.Line(inner, line, HudStyle.NormalFont - 1f, color));
            }
            else
            {
                _lineBlocks[brother].PaintFitted(ui, new RectF(inner.X, inner.Y + 3f, width, height), color, UiAlign.Left);
            }

            return height + 2f;
        }

        private void PaintTop(List<UiItem> ui, in HudInput input, bool isNew)
        {
            FloorState floor = input.Floor;
            int from = ui.Count;
            RectF objectives = _runPanel.PaintObjectives(ui, floor);
            FadeFrom(ui, from, _topFaders[0], objectives, input.DeltaSeconds, isNew);
            from = ui.Count;
            _runPanel.PaintRun(ui, HudLayout.Run, input.Session);
            FadeFrom(ui, from, _topFaders[1], HudLayout.Run, input.DeltaSeconds, isNew);
            from = ui.Count;
            _minimap.Paint(ui, input.Plan, floor);
            StageLabel.PaintUnderMap(ui, _texts, floor, _minimap.AreaOf(floor));
            FadeFrom(ui, from, _topFaders[2], _minimap.AreaOf(floor), input.DeltaSeconds, isNew);
            Npc boss = RunPanel.FindBoss(floor);
            if (boss != null)
            {
                from = ui.Count;
                _bossPanel.Paint(ui, HudLayout.Boss, floor, boss);
                FadeFrom(ui, from, _topFaders[3], HudLayout.Boss, input.DeltaSeconds, isNew);
            }

            if (_entrance.Paint(ui, floor, _blockers))
            {
                return;
            }

            from = ui.Count;
            RectF middle = _bannerLeft > 0f ? _toastPainter.PaintBanner(ui, floor, _bannerLeft) : _toastPainter.Paint(ui, _messages.Toasts);
            FadeFrom(ui, from, _topFaders[4], middle, input.DeltaSeconds, isNew);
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
