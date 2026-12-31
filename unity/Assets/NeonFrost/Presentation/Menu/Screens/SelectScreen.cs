using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Führt die Heldenwahl: Jeder tritt mit seinem eigenen Gerät bei, wählt Bruder und Klasse und meldet sich bereit (W-01).
    /// Beim Fortsetzen stehen die Klassen fest, und es geht nur noch um die Geräte.
    /// </summary>
    public sealed class SelectScreen : Screen
    {
        /// <summary>So lange können beide nach der letzten Zusage noch zurück.</summary>

        private readonly List<ClassDef> _classes = new List<ClassDef>();
        private readonly HeroCard[] _cards;
        private readonly SelectPainter _painter;
        private readonly int _keyboardBrother;
        private ConfirmDialog _solo;
        private float _readySeconds;
        private bool _isSoloAgreed;

        /// <param name="save">Spielstand, der fortgesetzt wird, oder null für einen neuen Lauf.</param>
        /// <param name="keyboardBrother">Bruder, den Tastatur und Maus zuerst bekommen: 0 Kai, 1 Milo.</param>
        /// <param name="showsHidden">Wahr, sobald die Geheimklasse freigeschaltet ist.</param>
        public SelectScreen(ScreenServices services, SaveGame save, string bigClass, string smallClass, int keyboardBrother,
            bool showsHidden = false) : base(services)
        {
            IsResuming = save != null;
            _keyboardBrother = keyboardBrother;
            foreach (ClassDef playable in services.Content.Classes.All)
            {
                if (!playable.IsHidden || showsHidden)
                {
                    _classes.Add(playable);
                }
            }

            _classes.Sort((a, b) => a.Order.CompareTo(b.Order));
            _cards = new[]
            {
                CreateCard(0, save != null ? save.BigClass : bigClass, save != null),
                CreateCard(1, save != null ? save.SmallClass : smallClass, save != null)
            };
            if (save != null)
            {
                var summary = new SaveSummary(services, save);
                foreach (SavedBrother brother in save.Brothers)
                {
                    _cards[(int)brother.Brother].SavedText = summary.CardOf(brother);
                }
            }

            _painter = new SelectPainter(services);
            services.Seats.Release(0);
            services.Seats.Release(1);
        }

        /// <summary>Wahr, wenn danach der Spielstand weitergeht und kein neuer Lauf beginnt.</summary>
        public bool IsResuming { get; }

        /// <summary>Gewählte Klasse eines Bruders; leer, wenn er nicht mitspielt.</summary>
        public string ClassOf(int brother)
        {
            return _cards[brother].IsReady ? _cards[brother].Class.Id : "";
        }

        public override void Paint(List<UiItem> ui)
        {
            _painter.Paint(ui, _cards, IsComplete);
            _solo?.Paint(ui);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            DropLostPads(input.Raw);
            if (_solo != null)
            {
                AnswerSolo(_solo.Update(input.Shared, input.DeltaSeconds));
                return FlowStep.None;
            }

            bool wantsOut = Handle(input.Mapper.KeyboardMenu, OwnerOfKeyboard(), -1);
            for (int slot = 0; slot < RawInput.MaxPads; slot++)
            {
                if (input.Raw.Pad(slot).Connected)
                {
                    int id = input.Raw.Pad(slot).DeviceId;
                    wantsOut |= Handle(input.Mapper.PadMenu(slot), OwnerOfPad(id), id);
                }
            }

            _readySeconds = IsComplete ? _readySeconds + input.DeltaSeconds : 0f;
            bool isStarting = _readySeconds >= Services.Content.Tuning.Menu.StartHoldSeconds;
            return isStarting ? FlowStep.StartRun : wantsOut ? FlowStep.Close : FlowStep.None;
        }

        private bool IsComplete => _solo == null && (_cards[0].IsReady || !_cards[0].IsNeeded || _isSoloAgreed)
            && (_cards[1].IsReady || !_cards[1].IsNeeded || _isSoloAgreed) && (_cards[0].IsReady || _cards[1].IsReady);

        private HeroCard CreateCard(int brother, string classId, bool isFixed)
        {
            var card = new HeroCard { Brother = brother, IsFixed = isFixed, IsNeeded = !isFixed || classId.Length > 0 };
            int index = _classes.FindIndex(playable => playable.Id == classId);
            card.ClassIndex = index < 0 ? 0 : index;
            card.Class = isFixed && classId.Length > 0 ? Services.Content.Classes[classId] : _classes[card.ClassIndex];
            return card;
        }

        private int OwnerOfKeyboard()
        {
            return Services.Seats.Device(0) == SeatDevice.KeyboardMouse ? 0
                : Services.Seats.Device(1) == SeatDevice.KeyboardMouse ? 1 : -1;
        }

        private int OwnerOfPad(int id)
        {
            for (int i = 0; i < DeviceSeats.BrotherCount; i++)
            {
                if (Services.Seats.Device(i) == SeatDevice.Gamepad && Services.Seats.PadId(i) == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private void DropLostPads(RawInput raw)
        {
            for (int i = 0; i < DeviceSeats.BrotherCount; i++)
            {
                if (Services.Seats.Device(i) == SeatDevice.Gamepad && raw.FindPad(Services.Seats.PadId(i)) < 0)
                {
                    Leave(i);
                }
            }
        }

        // Wahr, wenn dieses Gerät den Bildschirm verlassen will: Zurück, ohne beigetreten zu sein.
        private bool Handle(in MenuInput input, int owner, int padId)
        {
            int clicked = input.PointerClicked ? SelectPainter.CardAt(input.Pointer) : -1;
            if (owner < 0)
            {
                bool wantsIn = input.Has(MenuButtons.Confirm) || clicked >= 0
                    || (input.Has(MenuButtons.Pause) && !input.Has(MenuButtons.Back));
                if (wantsIn)
                {
                    Join(padId, clicked);
                }

                return !wantsIn && input.Has(MenuButtons.Back);
            }

            HeroCard card = _cards[owner];
            int turn = (input.Has(MenuButtons.Right) ? 1 : 0) - (input.Has(MenuButtons.Left) ? 1 : 0);
            turn += clicked == owner ? SelectPainter.TurnAt(owner, input.Pointer) : 0;
            if (input.Has(MenuButtons.Back))
            {
                StepBack(owner);
            }
            else if (turn != 0)
            {
                Turn(card, turn);
            }
            else if (input.Has(MenuButtons.Up) || input.Has(MenuButtons.Down))
            {
                SwapBrother(owner);
            }
            else if (input.Has(MenuButtons.Confirm) || clicked == owner)
            {
                Confirm(card);
            }

            return false;
        }

        private void Join(int padId, int wished)
        {
            int brother = wished >= 0 ? wished : padId < 0 ? _keyboardBrother : 1 - _keyboardBrother;
            if (!IsFree(brother))
            {
                brother = 1 - brother;
            }

            if (!IsFree(brother))
            {
                Services.Play(MenuEventKind.Denied);
                return;
            }

            if (padId < 0)
            {
                Services.Seats.AssignKeyboard(brother);
            }
            else
            {
                Services.Seats.AssignPad(brother, padId);
            }

            _isSoloAgreed = false;
            Services.Play(MenuEventKind.Activated);
        }

        private bool IsFree(int brother)
        {
            return _cards[brother].IsNeeded && Services.Seats.Device(brother) == SeatDevice.None;
        }

        private void StepBack(int owner)
        {
            if (_cards[owner].IsReady)
            {
                _cards[owner].IsReady = false;
                _isSoloAgreed = false;
            }
            else
            {
                Leave(owner);
            }

            Services.Play(MenuEventKind.Back);
        }

        private void Leave(int brother)
        {
            Services.Seats.Release(brother);
            _cards[brother].IsReady = false;
            _isSoloAgreed = false;
        }

        private void Turn(HeroCard card, int steps)
        {
            if (card.IsReady || card.IsFixed)
            {
                Services.Play(MenuEventKind.Denied);
                return;
            }

            card.ClassIndex = (card.ClassIndex + steps + _classes.Count) % _classes.Count;
            card.Class = _classes[card.ClassIndex];
            Services.Play(MenuEventKind.Changed);
        }

        // Die Klasse bleibt beim Bruder, nur das Gerät wechselt.
        private void SwapBrother(int owner)
        {
            int other = 1 - owner;
            if (_cards[owner].IsReady || _cards[other].IsReady || !_cards[other].IsNeeded)
            {
                Services.Play(MenuEventKind.Denied);
                return;
            }

            Services.Seats.Swap();
            Services.Play(MenuEventKind.Moved);
        }

        private void Confirm(HeroCard card)
        {
            if (!card.IsReady)
            {
                card.IsReady = true;
                Services.Sounds.Add("powerup");
                return;
            }

            int other = 1 - card.Brother;
            if (_cards[other].IsNeeded && Services.Seats.Device(other) == SeatDevice.None && !_isSoloAgreed && !card.IsFixed)
            {
                Hud.UiTexts texts = Services.Texts;
                string name = texts.Get(Hud.HudStyle.NameKey(other));
                _solo = new ConfirmDialog(Services, texts.Fill("menu.solo_title", "other", name), texts.Get("menu.solo_text"),
                    texts.Get("menu.solo_yes"), texts.Fill("menu.solo_wait", "other", name));
            }
        }

        private void AnswerSolo(DialogAnswer answer)
        {
            if (answer != DialogAnswer.Open)
            {
                _isSoloAgreed = answer == DialogAnswer.Yes;
                _solo = null;
            }
        }
    }
}
