using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Erklärt Alarm und Fahndung: wer kommt, wann, von wo und warum. Ein bloßer Verdacht meldet sich nur ab und zu, damit
    /// eine Reihe kleiner Taten das Bild nicht mit Meldungen füllt.
    /// </summary>
    public sealed class AlarmMessages
    {
        private readonly HudTuning _tuning;
        private readonly UiTexts _texts;
        private readonly ToastQueue _toasts;
        private string _reason = "";
        private float _suspicionLeft;

        public AlarmMessages(HudTuning tuning, UiTexts texts, ToastQueue toasts)
        {
            _tuning = tuning;
            _texts = texts;
            _toasts = toasts;
        }

        public void StartFloor()
        {
            _reason = "";
            _suspicionLeft = 0f;
        }

        public void Update(float deltaSeconds)
        {
            _suspicionLeft -= deltaSeconds;
        }

        public void Read(in SimEvent simEvent, in HudInput input)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.Reinforcement:
                    _toasts.Show(_texts.Fill("notices.reinforcement", (int)simEvent.Amount, Seconds(simEvent.Amount2)),
                        ToastQueue.MaxImportance);
                    break;
                case SimEventKind.ReinforcementStage:
                    ShowStage(simEvent, input);
                    break;
                case SimEventKind.PatrolAnnounced:
                    string announcement = simEvent.Amount2 > 0f ? "notices.raid" : "notices.patrol";
                    _toasts.Show(_texts.Fill(announcement, "n", _texts.Number(Seconds(simEvent.Amount)), "name",
                        HudCompass.From(_texts, input.Floor, simEvent.Pos, _tuning.NearbyPx)), 2);
                    break;
                case SimEventKind.AlarmChanged when simEvent.Amount <= 0f && !IsStillWatched(input):
                    _toasts.Show(_texts.Get("notices.alarm_over"), 0);
                    break;
                case SimEventKind.Crime:
                    ShowCrime(simEvent, input);
                    break;
                case SimEventKind.WantedChanged:
                    ShowWanted((int)simEvent.Amount, (int)simEvent.Amount2);
                    break;
            }
        }

        private static int Seconds(float seconds)
        {
            return (int)MathF.Ceiling(seconds);
        }

        // Kommt gerade Verstärkung oder wird sie abbestellt, sagt schon deren Meldung, wie es steht.
        private static bool IsStillWatched(in HudInput input)
        {
            bool isWatched = input.Floor.Alarm.ReinforcementLeft > 0f || input.Floor.Alarm.IsActive;
            for (int i = 0; i < input.Events.Count; i++)
            {
                isWatched |= input.Events[i].Kind == SimEventKind.ReinforcementStage;
            }

            return isWatched;
        }

        private void ShowStage(in SimEvent simEvent, in HudInput input)
        {
            switch (simEvent.Key)
            {
                case "soon":
                    _toasts.Show(_texts.Fill("notices.reinforcement_soon", Seconds(simEvent.Amount2)), ToastQueue.MaxImportance);
                    break;
                case "arrived":
                    _toasts.Show(_texts.Fill("notices.reinforcement_arrived", "n", _texts.Number((int)simEvent.Amount), "name",
                        HudCompass.From(_texts, input.Floor, simEvent.Pos, _tuning.NearbyPx)), ToastQueue.MaxImportance);
                    break;
                case "searching":
                    _toasts.Show(_texts.Get("notices.reinforcement_searching"), 1);
                    break;
                default:
                    _toasts.Show(_texts.Get("notices.reinforcement_cancelled"), 2);
                    break;
            }
        }

        private void ShowCrime(in SimEvent simEvent, in HudInput input)
        {
            _reason = _texts.Get("wanted.crime_" + (simEvent.Amount2 > 0f ? "police_" : "") + simEvent.Key);
            if (input.Session.Run.Wanted.Stars > 0 || _suspicionLeft > 0f)
            {
                return;
            }

            int witnesses = (int)simEvent.Amount;
            _suspicionLeft = _tuning.SuspicionPauseSeconds;
            _toasts.Show(witnesses == 0 ? _texts.Get("wanted.unseen")
                : witnesses == 1 ? _texts.Get("wanted.one_witness") : _texts.Fill("wanted.many_witnesses", witnesses), 1);
        }

        private void ShowWanted(int stars, int before)
        {
            IReadOnlyList<string> texts = _texts.All("wanted.stars");
            if (stars > before && stars <= texts.Count)
            {
                _toasts.Show(_reason.Length == 0 ? texts[stars - 1]
                    : _texts.Fill("wanted.because", "text", texts[stars - 1], "name", _reason), 2);
            }
            else if (stars == 0 && before > 0)
            {
                _toasts.Show(_texts.Get("notices.wanted_over"), 0);
            }
            else if (stars < before)
            {
                _toasts.Show(_texts.Fill("wanted.star_lost", stars), 0);
            }
        }
    }
}
