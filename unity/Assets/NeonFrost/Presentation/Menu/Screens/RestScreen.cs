using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Führt das Lagerfeuer zwischen zwei Ebenen (W-37): erst reden die Brüder, dann wählt jeder an seinem Gerät. Sind beide
    /// bereit, geht es weiter.
    /// </summary>
    public sealed class RestScreen : Screen
    {
        private const float LockSeconds = 0.4f;

        private readonly GameSession _session;
        private readonly CampScene _scene;
        private readonly CampTalk _talk;
        private readonly RestColumn[] _columns = new RestColumn[DeviceSeats.BrotherCount];
        private readonly string _skipHint;
        private float _chooseAge;
        private float _readySeconds;

        public RestScreen(ScreenServices services, GameSession session) : base(services)
        {
            _session = session;
            int floorDone = session.Run.Floor - 1;
            _scene = new CampScene(services, session.Run, floorDone);
            _talk = new CampTalk(services, _scene, services.Texts.All("dialogs.campfire_" + services.Texts.Number(floorDone)),
                services.Content.Tuning.Menu);
            for (int i = 0; i < _columns.Length; i++)
            {
                if (session.Run.LoadoutOf((BrotherId)i) != null)
                {
                    _columns[i] = new RestColumn(services, session, (BrotherId)i);
                }
            }

            _skipHint = services.Texts.Fill("menu.rest_skip", "key", Both(GameKey.Enter, PadButtons.A), "other",
                Both(GameKey.Escape, PadButtons.B));
        }

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            _scene.Paint(ui, Services.Seconds);
            if (_talk.IsDone)
            {
                // Nur die Stadt tritt hinter die Karten zurück; Brüder und Feuer bleiben hell.
                ui.Add(UiItem.Panel(new RectF(0f, 0f, ViewPlan.LogicalWidth, CampScene.GroundTop), new Rgba(6, 8, 20, 150)));
            }

            ScreenArt.Title(ui, texts.Fill("menu.rest_title", _session.Run.Floor - 1));
            if (!_talk.IsDone)
            {
                PaintTalk(ui);
                return;
            }

            for (int i = 0; i < _columns.Length; i++)
            {
                _columns[i]?.Paint(ui, texts.Get(HudStyle.NameKey(1 - i)));
            }

            ScreenArt.Footer(ui, texts.Fill("menu.rest_purse", _session.Run.Credits, _session.Run.Chips), HudStyle.Amber);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (!_talk.IsDone)
            {
                _talk.Update(input.Shared, input.DeltaSeconds);
                return FlowStep.None;
            }

            _chooseAge += input.DeltaSeconds;
            if (_chooseAge < LockSeconds)
            {
                return FlowStep.None;
            }

            bool hasDecided = false;
            for (int i = 0; i < _columns.Length; i++)
            {
                hasDecided |= _columns[i] != null && _columns[i].Update(MenuFor(i, input));
            }

            if (hasDecided)
            {
                Rebuild();
                return FlowStep.SaveRun;
            }

            _readySeconds = AreAllReady() ? _readySeconds + input.DeltaSeconds : 0f;
            return _readySeconds >= Services.Content.Tuning.Menu.RestLeaveSeconds ? FlowStep.FinishRest : FlowStep.None;
        }

        private void PaintTalk(List<UiItem> ui)
        {
            ui.Add(TextFit.Line(new RectF(340f, 72f, 600f, 24f), Services.Texts.Get("menu.rest_subtitle"), HudStyle.NormalFont + 1f,
                HudStyle.Text, UiAlign.Center));
            _talk.Paint(ui);
            ScreenArt.Footer(ui, _skipHint, HudStyle.Dim);
        }

        // Fehlt das Gerät eines Bruders, darf der andere für ihn wählen, sobald er selbst fertig ist.
        private MenuInput MenuFor(int brother, in ScreenInput input)
        {
            if (Services.Seats.IsConnected(brother))
            {
                return input.Mapper.MenuOf(brother);
            }

            RestColumn other = _columns[1 - brother];
            return other == null || other.IsReady ? input.Shared : default;
        }

        private void Rebuild()
        {
            foreach (RestColumn column in _columns)
            {
                column?.Build();
            }
        }

        private bool AreAllReady()
        {
            foreach (RestColumn column in _columns)
            {
                if (column != null && !column.IsReady)
                {
                    return false;
                }
            }

            return true;
        }

        private string Both(GameKey key, PadButtons button)
        {
            return Services.Keys.Of(InputSource.Of(key)) + " / " + Services.Keys.Of(InputSource.Of(button));
        }
    }
}
