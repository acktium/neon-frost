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
        private const string NumberMark = "{n}";

        private readonly ContentDb _content;
        private readonly UiTexts _texts;
        private readonly KeyNames _keys;
        private readonly bool[] _isPadLost = new bool[DeviceSeats.BrotherCount];
        private readonly AlarmMessages _alarm;
        private readonly FirstHints _hints;
        private readonly GearMessages _gear;
        private readonly HackTexts _hacks;

        public HudMessages(ContentDb content, UiTexts texts, KeyNames keys)
        {
            _content = content;
            _texts = texts;
            _keys = keys;
            Toasts = new ToastQueue(content.Tuning.Feedback);
            _alarm = new AlarmMessages(content.Tuning.Hud, texts, Toasts);
            _hints = new FirstHints(content, texts, Toasts, keys);
            Lines = new BrotherLines(content.Tuning);
            _gear = new GearMessages(content, texts, Toasts, Lines, _hints);
            _hacks = new HackTexts(texts);
        }

        public ToastQueue Toasts { get; }

        /// <summary>Kurze Zeilen über den Kästen der Brüder.</summary>
        public BrotherLines Lines { get; }

        /// <summary>Neue Ebene: Altes weg; auf der ersten höchstens drei Hinweise zum Einstieg.</summary>
        public void StartFloor(FloorState floor)
        {
            Toasts.Clear();
            Lines.Clear();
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
            Lines.Update(deltaSeconds);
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
                _gear.Read(simEvent, input.Floor);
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
                case SimEventKind.BossAwake when input.Floor.FindActor(simEvent.SourceId) is Npc boss && boss.IsBoss:
                    Toasts.Show(_texts.Fill("notices.boss_awake", "name", boss.Boss.Name), ToastQueue.MaxImportance);
                    break;
                case SimEventKind.Revived:
                    ShowRevived(simEvent, input.Floor);
                    break;
            }
        }

        internal static int BrotherOf(FloorState floor, int id)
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
            text = text.IndexOf(NumberMark, StringComparison.Ordinal) < 0 ? text
                : text.Replace(NumberMark, _texts.Number((int)MathF.Round(simEvent.Amount2)));
            text = brother < 0 ? _keys.FillShared(text) : _keys.Fill(text, input.KindOf(brother));
            Toasts.Show(text, simEvent.Kind == SimEventKind.BossPhase ? ToastQueue.MaxImportance : (int)simEvent.Amount);
        }

        private void ShowRefusal(in SimEvent simEvent, in HudInput input)
        {
            int brother = BrotherOf(input.Floor, simEvent.SourceId);
            if (brother >= 0 && simEvent.Key.Length > 0)
            {
                Lines.Set(brother, _keys.Fill(_texts.Get(simEvent.Key), input.KindOf(brother)), isRefusal: true);
            }
        }

        private void ShowHack(in SimEvent simEvent, FloorState floor)
        {
            int brother = BrotherOf(floor, simEvent.SourceId);
            if (brother >= 0)
            {
                var program = (HackProgram)(int)simEvent.Amount;
                Lines.Set(brother, _texts.Fill("hud.hack_chosen", "name", _hacks.NameOf(program), "text", _hacks.HintOf(program)),
                    isRefusal: false);
            }
        }

        // Weckt ein Klon-Chip beide, sagt das schon seine eigene Meldung.
        private void ShowRevived(in SimEvent simEvent, FloorState floor)
        {
            int brother = BrotherOf(floor, simEvent.TargetId);
            if (brother >= 0 && simEvent.Key != "chip")
            {
                bool isHeart = simEvent.Key == "second";
                Toasts.Show(_texts.Fill(isHeart ? "notices.second_heart" : "notices.revived", "name",
                    _texts.Get(HudStyle.NameKey(brother))), isHeart ? 2 : 1);
            }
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

            // Die Partie steht hier schon auf dem Boden, auf den es zurückging.
            FloorState landed = session.Floor;
            int place = StageLabel.HasStages(landed.Def) ? landed.Stage : (int)simEvent.Amount;
            Toasts.Show(_texts.Fill(StageLabel.KeyFor(landed, "notices.setback"), place, (int)simEvent.Amount2), ToastQueue.MaxImportance);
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
    }
}
