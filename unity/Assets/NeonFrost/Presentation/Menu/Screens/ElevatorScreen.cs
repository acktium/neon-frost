using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeigt die Fahrt von einer Etage des End Towers zur nächsten: Aussicht und ein paar Worte der Brüder. Sie endet von selbst
    /// oder sobald jeder, der mitspielt und ein Gerät hat, sie überspringt; allein nimmt keiner dem anderen das Gespräch weg.
    /// </summary>
    public sealed class ElevatorScreen : Screen
    {
        private const float LineTop = 520f;
        private const float LineHeight = 40f;

        private readonly ElevatorScene _scene;
        private readonly IReadOnlyList<string> _lines;
        private readonly bool[] _wantsOn = new bool[DeviceSeats.BrotherCount];
        private readonly float _duration;
        private readonly string _title;
        private readonly string _hint;

        public ElevatorScreen(ScreenServices services, GameSession session)
            : base(services, services.Content.Tuning.Menu.RideLockSeconds)
        {
            int to = session.Run.Stage;
            FloorDef floor = services.Content.Floors.All[session.Run.Floor - 1];
            _duration = services.Content.Tuning.Menu.RideSeconds;
            _scene = new ElevatorScene(services, session.Run, floor, to);
            _lines = services.Texts.All("dialogs.ride_" + services.Texts.Number(to - 1));
            _title = StageLabel.Of(services.Texts, floor, to);
            _hint = services.Texts.Fill(_scene.IsHere(0) && _scene.IsHere(1) ? "menu.ride_skip" : "menu.ride_skip_solo", "key",
                ScreenArt.ConfirmKeys(services));
        }

        public override void Paint(List<UiItem> ui)
        {
            float way = MathUtil.Clamp01(Age / _duration);
            _scene.Paint(ui, way, Services.Seconds);
            ScreenArt.Title(ui, _title);
            int current = Math.Min(_lines.Count - 1, (int)(way * _lines.Count));
            for (int i = 0; i <= current; i++)
            {
                ui.Add(TextFit.Line(new RectF(140f, LineTop + i * LineHeight, 1000f, LineHeight), _lines[i], 22f,
                    i == current ? HudStyle.Text : HudStyle.Dim, UiAlign.Center));
            }

            ScreenArt.Footer(ui, Hint(), HudStyle.Dim);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            bool canSkip = false;
            bool isWaiting = false;
            for (int i = 0; i < _wantsOn.Length; i++)
            {
                MenuInput menu = input.Mapper.MenuOf(i);
                _wantsOn[i] |= menu.Has(MenuButtons.Confirm) || menu.Has(MenuButtons.Back) || menu.PointerClicked;
                bool counts = _scene.IsHere(i) && Services.Seats.IsConnected(i);
                canSkip |= counts && _wantsOn[i];
                isWaiting |= counts && !_wantsOn[i];
            }

            return Age >= _duration || canSkip && !isWaiting ? FlowStep.FinishRide : FlowStep.None;
        }

        // Hat einer schon gedrückt, steht da, auf wen es noch ankommt.
        private string Hint()
        {
            for (int i = 0; i < _wantsOn.Length; i++)
            {
                if (_wantsOn[i] && _scene.IsHere(i))
                {
                    return Services.Texts.Fill("menu.ride_ready", "name", Services.Texts.Get(HudStyle.NameKey(i)));
                }
            }

            return _hint;
        }
    }
}
