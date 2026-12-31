using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Ändert die Tasten eines Geräts: Zeile bestätigen, neue Taste drücken. War sie vergeben, tauschen beide.</summary>
    public sealed class BindingsScreen : Screen
    {
        private const string ResetId = "@reset";
        private const string BackId = "@back";
        private const float NameWidth = 330f;

        private readonly DeviceKind _device;
        private readonly List<MenuEntry> _entries = new List<MenuEntry>();
        private readonly List<GameAction> _actions = new List<GameAction>();
        private readonly MenuList _list;
        private readonly MenuModelStyle _style = new MenuModelStyle { RowHeight = 34f, RowGap = 3f, FontSize = 18f, IsCentered = false };
        private readonly RectF _area = new RectF(290f, 96f, 700f, 560f);
        private SourceCapture _capture;
        private GameAction _wanted;
        private string _message;

        public BindingsScreen(ScreenServices services, DeviceKind device) : base(services)
        {
            _device = device;
            GameAction first = device == DeviceKind.Gamepad ? GameAction.Fire : GameAction.MoveUp;
            for (GameAction action = first; (int)action < Bindings.ActionCount; action++)
            {
                _actions.Add(action);
                _entries.Add(MenuEntry.Action(action.ToString(), services.Texts.Get(KeyNames.ActionKey(action))));
            }

            _entries.Add(MenuEntry.Action(ResetId, services.Texts.Get("menu.reset_keys")));
            _entries.Add(MenuEntry.Action(BackId, services.Texts.Get("menu.back")));
            _style.Icons = services.Icons;
            _list = new MenuList(_entries, _area, _style);
            _message = services.Texts.Get("menu.bind_help");
        }

        public override void Paint(List<UiItem> ui)
        {
            ScreenArt.Veil(ui);
            ScreenArt.Title(ui, Services.Texts.Get(_device == DeviceKind.Gamepad ? "menu.bind_pad" : "menu.bind_keyboard"));
            NeonFrame.Box(ui, Services.Icons, _area.Inflate(14f), HudStyle.Cyan);
            _list.Paint(ui, Services.Seconds);
            for (int i = 0; i < _actions.Count; i++)
            {
                RectF row = _list.RowRect(i);
                if (row.Top < _area.Top || row.Bottom > _area.Bottom + 1f)
                {
                    continue;
                }

                bool isWaiting = _capture != null && _wanted == _actions[i];
                string name = isWaiting ? "..." : Services.Keys.Of(_device, _actions[i]);
                ui.Add(TextFit.Line(new RectF(row.Right - NameWidth - _style.Padding, row.Y, NameWidth, row.Height), name, _style.FontSize,
                    _style.Value, UiAlign.Right));
            }

            ScreenArt.Footer(ui, _message, _capture != null ? HudStyle.Amber : HudStyle.Text);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (_capture != null)
            {
                Capture(input);
                return FlowStep.None;
            }

            MenuEvent result = _list.Update(input.Shared);
            Services.Play(result.Kind);
            if (result.Kind != MenuEventKind.Activated)
            {
                return result.Kind == MenuEventKind.Back ? FlowStep.Close : FlowStep.None;
            }

            if (result.Entry.Id == BackId)
            {
                return FlowStep.Close;
            }

            if (result.Entry.Id == ResetId)
            {
                Services.Settings.Bindings.Reset(_device);
                Services.Settings.NoteBindingsChange();
                return FlowStep.None;
            }

            _wanted = _actions[_list.SelectedIndex];
            _capture = new SourceCapture(_device, Services.Content.Tuning.Menu.CaptureMaxSeconds);
            InputSource cancel = _device == DeviceKind.Gamepad ? InputSource.Of(PadButtons.Start) : InputSource.Of(GameKey.Escape);
            _message = Services.Texts.Fill("menu.press_new", "name", result.Entry.Label, "key", Services.Keys.Of(cancel));
            return FlowStep.None;
        }

        private void Capture(in ScreenInput input)
        {
            InputSource source = _capture.Update(input.Raw, input.DeltaSeconds);
            if (_capture.IsCancelled)
            {
                _capture = null;
                _message = Services.Texts.Get("menu.bind_cancelled");
                Services.Play(MenuEventKind.Back);
                return;
            }

            if (source.Kind == SourceKind.None)
            {
                return;
            }

            _capture = null;
            RebindOutcome outcome = Services.Settings.Bindings.Rebind(_device, _wanted, source);
            bool isDone = outcome == RebindOutcome.Done || outcome == RebindOutcome.Swapped;
            if (isDone)
            {
                Services.Settings.NoteBindingsChange();
            }

            Services.Play(isDone ? MenuEventKind.Activated : MenuEventKind.Denied);
            _message = Describe(outcome, source);
        }

        private string Describe(RebindOutcome outcome, InputSource source)
        {
            string name = Services.Texts.Get(KeyNames.ActionKey(_wanted));
            string key = Services.Keys.Of(source);
            switch (outcome)
            {
                case RebindOutcome.Done: return Services.Texts.Fill("menu.bind_done", "name", name, "key", key);
                case RebindOutcome.Swapped: return Services.Texts.Fill("menu.bind_swapped", "name", name, "key", key);
                case RebindOutcome.Reserved: return Services.Texts.Fill("menu.bind_reserved", "key", key);
                default: return Services.Texts.Get("menu.bind_not_possible");
            }
        }
    }
}
