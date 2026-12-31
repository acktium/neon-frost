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
                MenuEntry.Action(RestartId, texts.Get("menu.restart_floor")),
                MenuEntry.Action(MenuId, texts.Get("menu.to_menu"))
            };
            entries[3].Enabled = AnyoneStands(session.Floor);
            _list = new MenuList(entries, new RectF(70f, 150f, 400f, 240f), new MenuModelStyle());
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
            _list.Paint(ui);
            if (_reason != null)
            {
                ui.Add(TextFit.Line(new RectF(70f, 92f, 1140f, 30f), _reason, HudStyle.NormalFont + 2f, HudStyle.Amber, UiAlign.Center));
            }

            if (!AnyoneStands(_session.Floor))
            {
                ui.Add(TextFit.Line(new RectF(70f, 376f, 400f, 24f), texts.Get("menu.restart_blocked"), HudStyle.SmallFont, HudStyle.Dim));
            }

            PaintObjectives(ui, new RectF(530f, 150f, 680f, 420f));
            PaintMods(ui);
            _tipBlock.Paint(ui, _tip, new RectF(160f, 648f, 960f, 50f), HudStyle.NormalFont, HudStyle.Dim, UiAlign.Center);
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
                case RestartId: return Ask(FlowStep.RestartFloor, "menu.restart_title", "menu.restart_text", "menu.restart_yes");
                case MenuId: return Ask(FlowStep.ToMenu, "menu.to_menu_title", LeaveKey(), "menu.to_menu_yes");
                default: return FlowStep.Close;
            }
        }

        // Der Kern sagt, was Gehen kostet; hier steht nur der passende Satz.
        private string LeaveKey()
        {
            switch (Preview.LeaveCostOf(_session))
            {
                case LeaveCost.Chip: return "menu.to_menu_chip";
                case LeaveCost.Setback: return "menu.to_menu_setback";
                case LeaveCost.RunEnds: return "menu.to_menu_ends";
                default: return "menu.to_menu_text";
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
            ui.Add(UiItem.Panel(area, HudStyle.Panel));
            ui.Add(UiItem.Text(new RectF(area.X + 20f, area.Y + 10f, area.Width - 40f, 30f), texts.Get("menu.objectives"),
                HudStyle.BigFont, HudStyle.Cyan));
            float top = area.Y + 50f;
            IReadOnlyList<Objective> objectives = _session.Floor.Objectives;
            for (int i = 0; i < objectives.Count && i < _blocks.Length; i++)
            {
                Objective objective = objectives[i];
                bool isOpen = !objective.IsResolved;
                string title = objective.Title.Length > 0 ? objective.Title : objective.Def.Name;
                ui.Add(TextFit.Line(new RectF(area.X + 20f, top, area.Width - 180f, 24f), title, HudStyle.NormalFont + 1f,
                    isOpen ? HudStyle.Amber : HudStyle.Dim));
                if (!isOpen)
                {
                    bool isDone = objective.State.Status == ObjectiveStatus.Done;
                    ui.Add(UiItem.Text(new RectF(area.Right - 150f, top, 130f, 24f),
                        texts.Get(isDone ? "menu.objective_done" : "menu.objective_failed"), HudStyle.NormalFont,
                        isDone ? HudStyle.Good : HudStyle.Danger, UiAlign.Right));
                }

                top = _blocks[i].Paint(ui, objective.Description, new RectF(area.X + 20f, top + 24f, area.Width - 40f, 60f), 15f,
                    isOpen ? HudStyle.Text : HudStyle.Dim) + 14f;
            }
        }

        private void PaintMods(List<UiItem> ui)
        {
            foreach (Player player in _session.Floor.Players)
            {
                float top = 420f + (int)player.Brother * 76f;
                ui.Add(UiItem.Text(new RectF(70f, top, 400f, 22f), Services.Texts.Get(HudStyle.NameKey((int)player.Brother)),
                    HudStyle.NormalFont, HudStyle.OfBrother((int)player.Brother)));
                for (int i = 0; i < player.Mods.Mods.Count; i++)
                {
                    var place = new RectF(70f + i % 12 * 33f, top + 24f + i / 12 * 24f, 28f, 28f);
                    ui.Add(UiItem.Sprite(place, Services.Icons.Of(player.Mods.Mods[i]), Rgba.White));
                }
            }
        }
    }
}
