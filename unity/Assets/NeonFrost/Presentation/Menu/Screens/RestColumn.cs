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
    /// Führt in der Rast die Seite eines Bruders: ein Implantat wählen, auf Wunsch den Klon-Chip kaufen, bereit melden.
    /// Was angeboten wird und was es kostet, entscheidet der Kern.
    /// </summary>
    internal sealed class RestColumn
    {
        private const string ChipId = "@chip";
        private const string ReadyId = "@ready";
        private const float Width = 600f;
        private const float ListInset = 90f;
        private const float Top = 78f;
        private const float CardTop = 138f;

        // Karten, Weiter und Klon-Chip enden über den Köpfen der Brüder, die darunter am Feuer stehen.
        private const float ListTop = CardTop + OfferCards.Height + 10f;

        private readonly ScreenServices _services;
        private readonly GameSession _session;
        private readonly BrotherId _brother;
        private readonly List<MenuEntry> _entries = new List<MenuEntry>();
        private readonly OfferCards _cards;
        private readonly MenuModelStyle _style;
        private MenuList _list;
        private string _message;
        private bool _isOnCards;

        public RestColumn(ScreenServices services, GameSession session, BrotherId brother)
        {
            _services = services;
            _session = session;
            _brother = brother;
            _cards = new OfferCards(services, new RectF(Left, CardTop, Width, OfferCards.Height));
            _style = ScreenArt.Style(services);
            _style.Row = Shade;
            Build();
        }

        public bool IsReady { get; private set; }

        /// <summary>Wahr, wenn dieser Bruder noch ein Angebot hat und nichts gewählt hat.</summary>
        public bool MustChoose => Rest.OffersOf(_brother).Count > 0 && string.IsNullOrEmpty(Rest.ChosenOf(_brother));

        private RestState Rest => _session.Run.Rest;
        private float Left => _brother == BrotherId.Big ? 24f : 656f;

        // Kräftiger als sonst: Dahinter leuchten die Fenster der Stadt.
        private static Rgba Shade => new Rgba(8, 11, 24, 235);

        /// <summary>Wahr, wenn in diesem Bild etwas entschieden wurde, das gespeichert werden soll.</summary>
        public bool Update(in MenuInput input)
        {
            if (IsReady)
            {
                IsReady = !input.Has(MenuButtons.Back);
                return false;
            }

            if (input.Has(MenuButtons.Back))
            {
                // Eine Wahl, die schon eingebaut ist (Spielstand von früher), bleibt; dann tut Zurück nichts.
                return _session.Execute(RunCommand.UndoMod(_brother)).IsDone && PlayBack();
            }

            if (MustChoose && ChangeFocus(input))
            {
                _services.Play(MenuEventKind.Moved);
                return false;
            }

            if (_isOnCards)
            {
                MenuEventKind kind = _cards.Update(input);
                _services.Play(kind);
                return kind == MenuEventKind.Activated && Execute(RunCommand.ChooseMod(_brother, _cards.SelectedMod), "powerup");
            }

            MenuEvent result = _list.Update(input);
            _services.Play(result.Kind);
            if (result.Kind != MenuEventKind.Activated)
            {
                return false;
            }

            if (result.Entry.Id == ReadyId)
            {
                IsReady = true;
                return false;
            }

            return Execute(RunCommand.BuyChip(), "buy");
        }

        /// <summary>Baut Karten und Zeilen neu, weil sich Angebot oder Kasse geändert haben.</summary>
        public void Build()
        {
            // Kauft der eine, bleibt der andere auf seiner Zeile stehen. Wer eben eine Karte nahm, steht danach auf Weiter.
            string selected = _isOnCards ? null : _list?.Selected?.Id;
            _entries.Clear();
            _cards.Clear();
            foreach (string mod in Rest.OffersOf(_brother))
            {
                _cards.Add(mod, ModEffectText.Of(_services, _session, _brother, mod));
            }

            if (!MustChoose)
            {
                _entries.Add(MenuEntry.Action(ReadyId, _services.Texts.Get("menu.rest_go_on")));
            }

            if (!_session.Run.IsChipBought)
            {
                _entries.Add(MenuEntry.Action(ChipId, _services.Texts.Fill("menu.rest_buy_chip", Preview.ChipPriceAtRest(_session))));
            }

            _list = new MenuList(_entries, new RectF(Left + ListInset, ListTop, Width - ListInset * 2f, 90f), _style,
                _entries.Exists(entry => entry.Id == selected) ? selected : null);
            _isOnCards = MustChoose && (_isOnCards || selected != ChipId || _entries.Count == 0);
        }

        public void Paint(List<UiItem> ui, string otherName)
        {
            UiTexts texts = _services.Texts;
            int brother = (int)_brother;
            string playableClass = _session.Run.LoadoutOf(_brother).Class;
            var head = new RectF(Left, Top, Width, 48f);
            NeonFrame.Box(ui, _services.Icons, head, HudStyle.OfBrother(brother));
            ui.Add(UiItem.Sprite(new RectF(Left + 6f, Top + 4f, 40f, 40f), _services.Icons.Face(brother, playableClass), Rgba.White));
            ui.Add(UiItem.Text(new RectF(Left + 56f, Top, 110f, head.Height), texts.Get(HudStyle.NameKey(brother)), HudStyle.BigFont,
                HudStyle.OfBrother(brother), isBold: true));
            ui.Add(TextFit.Line(new RectF(Left + 170f, Top, Width - 186f, head.Height), Headline(), HudStyle.NormalFont + 1f,
                HudStyle.Text, UiAlign.Right));
            _cards.Paint(ui, Rest.ChosenOf(_brother) ?? "", _isOnCards);
            if (IsReady)
            {
                var done = new RectF(Left + ListInset, ListTop, Width - ListInset * 2f, 70f);
                NeonFrame.Box(ui, _services.Icons, done, HudStyle.Good);
                ui.Add(UiItem.Text(new RectF(done.X, done.Y + 4f, done.Width, 38f), texts.Get("menu.rest_done"), 28f, HudStyle.Good,
                    UiAlign.Center, isBold: true));
                ui.Add(TextFit.Line(new RectF(done.X, done.Y + 40f, done.Width, 24f), texts.Fill("menu.rest_wait", "other", otherName),
                    HudStyle.NormalFont, HudStyle.Dim, UiAlign.Center));
                return;
            }

            _list.HasFocus = !_isOnCards;
            _list.Paint(ui, _services.Seconds);
            if (Rest.ChosenOf(_brother).Length > 0)
            {
                bool isPad = _services.Seats.Device(brother) == SeatDevice.Gamepad;
                InputSource back = isPad ? InputSource.Of(PadButtons.B) : InputSource.Of(GameKey.Escape);
                float top = _list.RowRect(_entries.Count - 1).Bottom + 4f;
                var place = new RectF(Left + ListInset, top, Width - ListInset * 2f, 24f);
                ui.Add(UiItem.Panel(place, Shade));
                ui.Add(TextFit.Line(place, texts.Fill("menu.ready_hint", "key", _services.Keys.Of(back)),
                    HudStyle.NormalFont, HudStyle.Dim, UiAlign.Center));
            }

            if (_message != null)
            {
                ui.Add(TextFit.Line(new RectF(Left, 646f, Width, 26f), _message, HudStyle.NormalFont, HudStyle.Amber, UiAlign.Center));
            }
        }

        private bool PlayBack()
        {
            _message = null;
            _services.Play(MenuEventKind.Back);
            return true;
        }

        private bool Execute(RunCommand command, string sound)
        {
            CommandResult result = _session.Execute(command);
            if (result.IsDone)
            {
                _message = null;
                _services.Sounds.Add(sound);
                return true;
            }

            _message = result.Reason.Length > 0 ? _services.Texts.Get(result.Reason) : _services.Texts.Get("menu.rest_no_money");
            _services.Play(MenuEventKind.Denied);
            return false;
        }

        private string Headline()
        {
            UiTexts texts = _services.Texts;
            string chosen = Rest.ChosenOf(_brother);
            return MustChoose ? texts.Get("menu.rest_choose")
                : string.IsNullOrEmpty(chosen) ? texts.Get("menu.rest_nothing")
                : texts.Fill("menu.rest_chosen", "name", _services.Content.Mods[chosen].Name);
        }

        // Runter führt von den Karten zum Klon-Chip, hoch oder seitlich zurück; die Maus wechselt durch Zeigen.
        private bool ChangeFocus(in MenuInput input)
        {
            bool before = _isOnCards;
            bool points = input.HasPointer && (input.PointerMoved || input.PointerClicked);
            if (points && _cards.CardAt(input.Pointer) >= 0)
            {
                _isOnCards = true;
            }
            else if (points && _entries.Count > 0 && _list.RowRect(0).Contains(input.Pointer))
            {
                _isOnCards = false;
            }
            else if (_isOnCards && _entries.Count > 0 && input.Has(MenuButtons.Down))
            {
                _isOnCards = false;
            }
            else if (!_isOnCards && (input.Has(MenuButtons.Up) || input.Has(MenuButtons.Left) || input.Has(MenuButtons.Right)))
            {
                _isOnCards = true;
            }

            // Ein Klick wechselt und bestätigt zugleich; nur das bloße Wechseln verbraucht die Eingabe.
            return before != _isOnCards && !input.PointerClicked;
        }
    }
}
