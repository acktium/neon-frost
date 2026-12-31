using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Hält die Partie an und zeigt Menü, Aufträge und Implantate. Jedes Gerät darf es bedienen und weiterspielen.</summary>
    public sealed class PauseScreen : Screen
    {
        private const string ResumeId = "resume";
        private const string OptionsId = "options";
        private const string ControlsId = "controls";
        private const string RestartId = "restart";
        private const string MenuId = "menu";
        private const int MaxObjectives = 4;
        private const float LeftColumn = 60f;
        private const float LeftWidth = 440f;

        private readonly GameSession _session;
        private readonly string _reason;
        private readonly string _tip;
        private readonly MenuList _list;
        private readonly TextBlock[] _blocks = new TextBlock[MaxObjectives];
        private readonly TextBlock _tipBlock = new TextBlock();
        private ConfirmDialog _dialog;
        private FlowStep _pending;

        /// <param name="reason">Warum das Spiel von selbst anhielt (Gamepad weg, Fenster hinten); null bei Tastendruck.</param>
        /// <param name="tipNumber">Wählt den Tipp am unteren Rand.</param>
        public PauseScreen(ScreenServices services, GameSession session, string reason, int tipNumber) : base(services)
        {
            _session = session;
            _reason = reason;
            UiTexts texts = services.Texts;
            _tip = texts.Get("menu.loading_tip").Replace("{text}", services.Keys.FillShared(texts.Get("tips.loading", tipNumber)));
            var entries = new[]
            {
                MenuEntry.Action(ResumeId, texts.Get("menu.resume")),
                MenuEntry.Submenu(OptionsId, texts.Get("menu.options")),
                MenuEntry.Submenu(ControlsId, texts.Get("menu.controls")),
                MenuEntry.Action(RestartId, texts.Get(StageLabel.KeyFor(session.Floor, "menu.restart_floor"))),
                MenuEntry.Action(MenuId, texts.Get("menu.to_menu"))
            };
            entries[3].Enabled = AnyoneStands(session.Floor);
            _list = new MenuList(entries, new RectF(LeftColumn + 20f, 134f, LeftWidth - 40f, 216f), ScreenArt.Style(services));
            for (int i = 0; i < _blocks.Length; i++)
            {
                _blocks[i] = new TextBlock();
            }
        }

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            ScreenArt.Veil(ui);
            ScreenArt.Title(ui, texts.Get("menu.pause_title"));
            NeonFrame.Box(ui, Services.Icons, new RectF(LeftColumn, 116f, LeftWidth, 262f), HudStyle.Cyan);
            _list.Paint(ui, Services.Seconds);
            if (_reason != null)
            {
                ui.Add(TextFit.Line(new RectF(70f, 80f, 1140f, 30f), _reason, HudStyle.NormalFont + 2f, HudStyle.Amber, UiAlign.Center));
            }

            if (!AnyoneStands(_session.Floor))
            {
                ui.Add(TextFit.Line(new RectF(LeftColumn + 20f, 351f, LeftWidth - 40f, 24f), texts.Get("menu.restart_blocked"),
                    HudStyle.SmallFont,
                    HudStyle.Dim, UiAlign.Center));
            }

            PaintObjectives(ui, new RectF(524f, 116f, 696f, 502f));
            PaintMods(ui);
            float tipHeight = _tipBlock.Fit(_tip, 1000f, HudStyle.NormalFont);
            var tip = new RectF(120f, 634f, 1040f, tipHeight + 16f);
            ui.Add(UiItem.Panel(tip, new Rgba(6, 9, 20, 190)));
            NeonFrame.Border(ui, tip, HudStyle.Dim);
            _tipBlock.PaintFitted(ui, new RectF(140f, tip.Y + 8f, 1000f, tipHeight), HudStyle.Text, UiAlign.Center);
            _dialog?.Paint(ui);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (_dialog != null)
            {
                DialogAnswer answer = _dialog.Update(input.Shared, input.DeltaSeconds);
                _dialog = answer == DialogAnswer.Open ? _dialog : null;
                return answer == DialogAnswer.Yes ? _pending : FlowStep.None;
            }

            if (input.Shared.Has(MenuButtons.Pause))
            {
                Services.Play(MenuEventKind.Back);
                return FlowStep.Close;
            }

            MenuEvent result = _list.Update(input.Shared);
            Services.Play(result.Kind);
            return result.Kind == MenuEventKind.Back ? FlowStep.Close
                : result.Kind == MenuEventKind.Activated ? Open(result.Entry.Id) : FlowStep.None;
        }

        private static bool AnyoneStands(FloorState floor)
        {
            foreach (Player player in floor.Players)
            {
                if (!player.IsDowned)
                {
                    return true;
                }
            }

            return false;
        }

        private FlowStep Open(string id)
        {
            switch (id)
            {
                case OptionsId: return FlowStep.Options;
                case ControlsId: return FlowStep.Controls;
                case RestartId: return Ask(FlowStep.RestartFloor, StageLabel.KeyFor(_session.Floor, "menu.restart_title"),
                    StageLabel.KeyFor(_session.Floor, "menu.restart_text"), "menu.restart_yes");
                case MenuId: return Ask(FlowStep.ToMenu, "menu.to_menu_title", LeaveKey(), "menu.to_menu_yes");
                default: return FlowStep.Close;
            }
        }

        // Der Kern sagt, was Gehen kostet; hier steht nur der passende Satz.
        private string LeaveKey()
        {
            switch (Preview.LeaveCostOf(_session))
            {
                case LeaveCost.Chip: return StageLabel.KeyFor(_session.Floor, "menu.to_menu_chip");
                case LeaveCost.Setback: return StageLabel.SetbackKeyFor(_session.Floor, "menu.to_menu_setback");
                case LeaveCost.RunEnds: return "menu.to_menu_ends";
                default: return StageLabel.KeyFor(_session.Floor, "menu.to_menu_text");
            }
        }

        private FlowStep Ask(FlowStep step, string title, string text, string yes)
        {
            UiTexts texts = Services.Texts;
            _pending = step;
            _dialog = new ConfirmDialog(Services, texts.Get(title), texts.Get(text), texts.Get(yes), texts.Get("menu.cancel"));
            return FlowStep.None;
        }

        private void PaintObjectives(List<UiItem> ui, RectF area)
        {
            UiTexts texts = Services.Texts;
            NeonFrame.Box(ui, Services.Icons, area, HudStyle.Amber);
            ui.Add(UiItem.Text(new RectF(area.X + 20f, area.Y + 10f, area.Width - 40f, 30f), texts.Get("menu.objectives"),
                HudStyle.BigFont, HudStyle.Amber, isBold: true));
            float top = area.Y + 50f;
            IReadOnlyList<Objective> objectives = _session.Floor.Objectives;
            for (int i = 0; i < objectives.Count && i < _blocks.Length; i++)
            {
                Objective objective = objectives[i];
                bool isOpen = !objective.IsResolved;
                string title = objective.Title.Length > 0 ? objective.Title : objective.Def.Name;
                ui.Add(TextFit.Line(new RectF(area.X + 20f, top, area.Width - 180f, 24f), title, HudStyle.NormalFont + 1f,
                    isOpen ? HudStyle.Text : HudStyle.Dim, isBold: true));
                if (!isOpen)
                {
                    bool isDone = objective.State.Status == ObjectiveStatus.Done;
                    ui.Add(UiItem.Text(new RectF(area.Right - 150f, top, 130f, 24f),
                        texts.Get(isDone ? "menu.objective_done" : "menu.objective_failed"), HudStyle.NormalFont,
                        isDone ? HudStyle.Good : HudStyle.Danger, UiAlign.Right));
                }

                top = _blocks[i].Paint(ui, objective.Description, new RectF(area.X + 20f, top + 24f, area.Width - 40f, 60f), 15f,
                    HudStyle.Dim) + 14f;
            }
        }

        private void PaintMods(List<UiItem> ui)
        {
            foreach (Player player in _session.Floor.Players)
            {
                int brother = (int)player.Brother;
                var area = new RectF(LeftColumn, 392f + brother * 115f, LeftWidth, 111f);
                NeonFrame.Box(ui, Services.Icons, area, HudStyle.OfBrother(brother));
                ui.Add(UiItem.Sprite(new RectF(area.X + 12f, area.Y + 10f, 40f, 40f), Services.Icons.Face(brother, player.Class.Id),
                    Rgba.White));
                ui.Add(TextFit.Line(new RectF(area.X + 62f, area.Y + 8f, 200f, 22f), Services.Texts.Get(HudStyle.NameKey(brother)),
                    HudStyle.NormalFont + 2f, HudStyle.OfBrother(brother), isBold: true));
                ui.Add(TextFit.Line(new RectF(area.X + 62f, area.Y + 29f, 200f, 20f), player.Class.Name, HudStyle.SmallFont + 1f,
                    HudStyle.Dim));
                if (player.Mods.Mods.Count == 0)
                {
                    ui.Add(TextFit.Line(new RectF(area.X + 12f, area.Y + 62f, LeftWidth - 24f, 28f),
                        Services.Texts.Get("menu.no_implants"), HudStyle.SmallFont + 1f, HudStyle.Dim));
                }

                for (int i = 0; i < player.Mods.Mods.Count; i++)
                {
                    var place = new RectF(area.X + 12f + i % 13 * 32f, area.Y + 54f + i / 13 * 28f, 28f, 28f);
                    ui.Add(UiItem.Sprite(place, Services.Icons.Of(player.Mods.Mods[i]), Rgba.White));
                }
            }
        }
    }
}
