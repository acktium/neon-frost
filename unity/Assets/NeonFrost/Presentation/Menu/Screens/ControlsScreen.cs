using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeigt die Tasten beider Geräte nebeneinander, immer aus der gültigen Belegung, und führt zum Ändern.</summary>
    public sealed class ControlsScreen : Screen
    {
        private const string KeyboardId = "keyboard";
        private const string PadId = "pad";
        private const string BackId = "back";
        private const float RowHeight = 22f;
        private const float Top = 118f;

        private readonly MenuList _list;

        public ControlsScreen(ScreenServices services) : base(services)
        {
            UiTexts texts = services.Texts;
            var entries = new[]
            {
                MenuEntry.Submenu(KeyboardId, texts.Get("menu.bind_keyboard")),
                MenuEntry.Submenu(PadId, texts.Get("menu.bind_pad")),
                MenuEntry.Action(BackId, texts.Get("menu.back"))
            };
            _list = new MenuList(entries, new RectF(440f, 572f, 400f, 132f), ScreenArt.Style(services), BackId);
        }

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            ScreenArt.Veil(ui);
            ScreenArt.Title(ui, texts.Get("menu.controls"));
            NeonFrame.Box(ui, Services.Icons, new RectF(160f, 80f, 960f, 484f), HudStyle.Cyan);
            Row(ui, Top - RowHeight - 6f, texts.Get("menu.action"), texts.Get("menu.device_keyboard"), texts.Get("menu.device_pad"),
                HudStyle.Cyan);
            float top = Top;
            for (int i = 0; i < Bindings.ActionCount; i++)
            {
                var action = (GameAction)i;
                bool isMove = action <= GameAction.MoveRight;

                // Am Gamepad schleicht, wer den Stick nur wenig neigt; eine Taste braucht es dafür nicht.
                bool sneaksByStick = action == GameAction.Sneak
                    && Services.Settings.Bindings.Primary(DeviceKind.Gamepad, action).Kind == SourceKind.None;
                string pad = isMove ? texts.Get("menu.move_fixed") : sneaksByStick ? texts.Get("menu.sneak_pad")
                    : NameOf(DeviceKind.Gamepad, action);
                Row(ui, top, texts.Get(KeyNames.ActionKey(action)), NameOf(DeviceKind.KeyboardMouse, action), pad, HudStyle.Text);
                top += RowHeight;
            }

            Row(ui, top, texts.Get("menu.aim"), texts.Get("menu.aim_mouse"), texts.Get("menu.aim_pad"), HudStyle.Text);
            ui.Add(TextFit.Line(new RectF(190f, top + RowHeight + 6f, 900f, 24f), texts.Get("menu.zoom_help"), HudStyle.NormalFont - 1f,
                HudStyle.Dim, UiAlign.Center));
            _list.Paint(ui, Services.Seconds);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            MenuEvent result = _list.Update(input.Shared);
            Services.Play(result.Kind);
            if (result.Kind == MenuEventKind.Back)
            {
                return FlowStep.Close;
            }

            return result.Kind != MenuEventKind.Activated ? FlowStep.None
                : result.Entry.Id == KeyboardId ? FlowStep.BindKeyboard
                : result.Entry.Id == PadId ? FlowStep.BindPad : FlowStep.Close;
        }

        private static void Row(List<UiItem> ui, float top, string action, string keyboard, string pad, Rgba color)
        {
            ui.Add(TextFit.Line(new RectF(190f, top, 280f, RowHeight), action, HudStyle.NormalFont - 1f, HudStyle.Dim));
            ui.Add(TextFit.Line(new RectF(480f, top, 320f, RowHeight), keyboard, HudStyle.NormalFont - 1f, color));
            ui.Add(TextFit.Line(new RectF(810f, top, 280f, RowHeight), pad, HudStyle.NormalFont - 1f, color));
        }

        private string NameOf(DeviceKind device, GameAction action)
        {
            InputSource primary = Services.Settings.Bindings.Primary(device, action);
            InputSource second = Services.Settings.Bindings.Fixed(device, action);
            string name = Services.Keys.Of(device, action);
            return second.Kind == SourceKind.None || primary.Kind == SourceKind.None || second == primary
                ? name
                : Services.Texts.Fill("menu.two_keys", "key", name, "other", Services.Keys.Of(second));
        }
    }
}
