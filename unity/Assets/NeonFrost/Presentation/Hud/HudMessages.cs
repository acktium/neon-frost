using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Macht aus Ereignissen Meldungen für beide (ToastQueue) und kurze Zeilen über dem Kasten eines Bruders.
    /// Hier steht, was überhaupt eine Meldung wert ist; alles andere zeigt das Spiel selbst.
    /// </summary>
    public sealed class HudMessages
    {

        private readonly ContentDb _content;
        private readonly UiTexts _texts;
        private readonly KeyNames _keys;
        private readonly PickupNames _names;
        private readonly string[] _lines = new string[DeviceSeats.BrotherCount];
        private readonly bool[] _isRefusal = new bool[DeviceSeats.BrotherCount];
        private readonly float[] _lineLeft = new float[DeviceSeats.BrotherCount];
        private readonly bool[] _isPadLost = new bool[DeviceSeats.BrotherCount];
        private readonly AlarmMessages _alarm;
        private readonly FirstHints _hints;
        private readonly HackTexts _hacks;

        public HudMessages(ContentDb content, UiTexts texts, KeyNames keys)
        {
            _content = content;
            _texts = texts;
            _keys = keys;
            _names = new PickupNames(content, texts);
            Toasts = new ToastQueue(content.Tuning.Feedback);
            _alarm = new AlarmMessages(content.Tuning.Hud, texts, Toasts);
            _hints = new FirstHints(content, texts, Toasts, keys);
            _hacks = new HackTexts(texts);
        }

        public ToastQueue Toasts { get; }

        /// <summary>Kurze Zeile eines Bruders; null, wenn gerade keine zu sehen ist.</summary>
        public string LineOf(int brother)
        {
            return _lineLeft[brother] > 0f ? _lines[brother] : null;
        }

        /// <summary>Wahr, wenn die Zeile sagt, warum etwas nicht ging.</summary>
        public bool IsRefusal(int brother)
        {
            return _isRefusal[brother];
        }

        /// <summary>Neue Ebene: Altes weg; auf der ersten höchstens drei Hinweise zum Einstieg.</summary>
        public void StartFloor(FloorState floor)
        {
            Toasts.Clear();
            _lineLeft[0] = 0f;
            _lineLeft[1] = 0f;
            _alarm.StartFloor();
            if (floor.Number != 1)
            {
                return;
            }

            IReadOnlyList<string> tips = _texts.All("tips.start");
            for (int i = 0; i < tips.Count && i < ToastQueue.Capacity; i++)
            {
                Toasts.Show(_keys.FillShared(tips[i]), 0);
            }
        }

        public void Update(float deltaSeconds)
        {
            _lineLeft[0] -= deltaSeconds;
            _lineLeft[1] -= deltaSeconds;
            _alarm.Update(deltaSeconds);
        }

        public void Read(in HudInput input)
        {
            WatchPads(input);
            _hints.Look(input);
            for (int i = 0; i < input.Events.Count; i++)
            {
                SimEvent simEvent = input.Events[i];
                Read(simEvent, input);
                _alarm.Read(simEvent, input);
                _hints.Read(simEvent, input);
            }
        }

        private void Read(in SimEvent simEvent, in HudInput input)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.Notice:
                case SimEventKind.BossPhase:
                    ShowKey(simEvent, input);
                    break;
                case SimEventKind.Refused:
                    ShowRefusal(simEvent, input);
                    break;
                case SimEventKind.HackChanged:
                    ShowHack(simEvent, input.Floor);
                    break;
                case SimEventKind.PickedUp:
                    ShowPickup(simEvent, input);
                    break;
                case SimEventKind.ObjectiveChanged:
                    ShowObjective(simEvent, input.Floor);
                    break;
                case SimEventKind.ElevatorOpened:
                    Toasts.Show(_texts.Get("notices.elevator_open"), 2);
                    break;
                case SimEventKind.ChipsChanged when simEvent.Amount != 0f:
                    Toasts.Show(_texts.Fill("notices.chip_" + simEvent.Key, (int)simEvent.Amount2), 2);
                    break;
                case SimEventKind.FellBack:
                    ShowSetback(simEvent, input.Session);
                    break;
                case SimEventKind.WeatherChanged when _content.Tuning.Weather.States.Contains(simEvent.Key):
                    ShowWeather(_content.Tuning.Weather.States[simEvent.Key]);
                    break;
                case SimEventKind.ModInstalled when _content.Mods.Contains(simEvent.Key):
                    ShowMod(simEvent, input.Floor);
                    break;
            }
        }

        private static int BrotherOf(FloorState floor, int id)
        {
            return id != 0 && floor.FindActor(id) is Player player ? (int)player.Brother : -1;
        }

        private void ShowKey(in SimEvent simEvent, in HudInput input)
        {
            if (simEvent.Key.Length == 0)
            {
                return;
            }

            int brother = BrotherOf(input.Floor, simEvent.SourceId);
            string text = GangTexts.Fill(_texts.Get(simEvent.Key), simEvent, input.Floor, _texts);
            text = brother < 0 ? _keys.FillShared(text) : _keys.Fill(text, input.KindOf(brother));
            Toasts.Show(text, simEvent.Kind == SimEventKind.BossPhase ? ToastQueue.MaxImportance : (int)simEvent.Amount);
        }

        private void ShowRefusal(in SimEvent simEvent, in HudInput input)
        {
            int brother = BrotherOf(input.Floor, simEvent.SourceId);
            if (brother >= 0 && simEvent.Key.Length > 0)
            {
                SetLine(brother, _keys.Fill(_texts.Get(simEvent.Key), input.KindOf(brother)), isRefusal: true);
            }
        }

        private void ShowHack(in SimEvent simEvent, FloorState floor)
        {
            int brother = BrotherOf(floor, simEvent.SourceId);
            if (brother >= 0)
            {
                var program = (HackProgram)(int)simEvent.Amount;
                SetLine(brother, _texts.Fill("hud.hack_chosen", "name", _hacks.NameOf(program), "text", _hacks.HintOf(program)),
                    isRefusal: false);
            }
        }

        private void ShowPickup(in SimEvent simEvent, in HudInput input)
        {
            int brother = BrotherOf(input.Floor, simEvent.SourceId);
            string name = _names.Of(simEvent.Key);
            if (brother < 0 || name == null)
            {
                return;
            }

            int amount = (int)MathF.Round(simEvent.Amount);
            bool isMany = amount > 1 && !_content.Weapons.Contains(simEvent.Key);
            SetLine(brother, isMany
                ? _texts.Fill("hud.picked_many", "n", _texts.Number(amount), "name", name)
                : _texts.Fill("hud.picked", "name", name), isRefusal: false);
        }

        private void ShowObjective(in SimEvent simEvent, FloorState floor)
        {
            if (simEvent.Key != "done" && simEvent.Key != "failed")
            {
                return;
            }

            foreach (Objective objective in floor.Objectives)
            {
                if (objective.Id == simEvent.TargetId)
                {
                    string title = objective.Title.Length > 0 ? objective.Title : objective.Def.Name;
                    int bonus = objective.State.WasSilent ? objective.State.RewardCredits - HudPreview.RewardOf(floor, objective) : 0;
                    Toasts.Show(bonus > 0
                        ? _texts.Fill("notices.objective_silent", "text", title, "n", _texts.Number(bonus))
                        : _texts.Fill(simEvent.Key == "done" ? "notices.objective_done" : "notices.objective_failed", "text", title),
                        simEvent.Key == "done" ? 1 : 2);
                }
            }
        }

        // Zwei Meldungen statt eines langen Satzes: erst was verloren ist, dann wie oft das noch gutgeht.
        private void ShowSetback(in SimEvent simEvent, GameSession session)
        {
            int left = HudPreview.SetbacksLeft(session);
            Toasts.Show(_texts.Fill("notices.setback", (int)simEvent.Amount, (int)simEvent.Amount2), ToastQueue.MaxImportance);
            Toasts.Show(left > 0 ? _texts.Fill("notices.setback_left", left) : _texts.Get("notices.setback_last"), 2);
        }

        private void ShowWeather(WeatherStateDef state)
        {
            Toasts.Show(state.Hint.Length > 0
                ? _texts.Fill("notices.weather_hint", "name", state.Name, "text", state.Hint)
                : _texts.Fill("notices.weather", "name", state.Name), 0);
        }

        private void WatchPads(in HudInput input)
        {
            for (int i = 0; i < _isPadLost.Length; i++)
            {
                bool isPad = input.Seats.Device(i) == SeatDevice.Gamepad;
                bool isLost = isPad && !input.Seats.IsConnected(i);
                if (_isPadLost[i] && isPad && !isLost)
                {
                    Toasts.Show(_texts.Get("notices.gamepad_back"), 0);
                }

                _isPadLost[i] = isLost;
            }
        }

        private void ShowMod(in SimEvent simEvent, FloorState floor)
        {
            int brother = BrotherOf(floor, simEvent.SourceId);
            if (brother >= 0)
            {
                Toasts.Show(_texts.Fill("notices.mod_installed", "name", _texts.Get(HudStyle.NameKey(brother)), "text",
                    _content.Mods[simEvent.Key].Name), 2);
            }
        }

        private void SetLine(int brother, string text, bool isRefusal)
        {
            _lines[brother] = text;
            _isRefusal[brother] = isRefusal;
            _lineLeft[brother] = _content.Tuning.Hud.LineSeconds;
        }
    }
}
