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
        private const float Width = 560f;
        private const float Top = 148f;
        private const float IconSize = 40f;

        // Drei Angebote und der Klon-Chip enden über den Köpfen der Brüder, die darunter am Feuer stehen.
        private const float OfferHeight = 84f;

        private readonly ScreenServices _services;
        private readonly GameSession _session;
        private readonly BrotherId _brother;
        private readonly List<MenuEntry> _entries = new List<MenuEntry>();
        private readonly List<TextBlock> _blocks = new List<TextBlock>();
        private readonly List<string> _effects = new List<string>();
        private readonly MenuModelStyle _style = new MenuModelStyle
        {
            RowHeight = OfferHeight, RowGap = 4f, Row = new Rgba(10, 14, 28, 235), SelectedRow = new Rgba(30, 60, 90, 245)
        };
        private MenuList _list;
        private string _message;

        public RestColumn(ScreenServices services, GameSession session, BrotherId brother)
        {
            _services = services;
            _session = session;
            _brother = brother;
            Build();
        }

        public bool IsReady { get; private set; }

        /// <summary>Wahr, wenn dieser Bruder noch ein Angebot hat und nichts gewählt hat.</summary>
        public bool MustChoose => Rest.OffersOf(_brother).Count > 0 && string.IsNullOrEmpty(Rest.ChosenOf(_brother));

        private RestState Rest => _session.Run.Rest;
        private float Left => _brother == BrotherId.Big ? 60f : 660f;

        /// <summary>Wahr, wenn in diesem Bild etwas entschieden wurde, das gespeichert werden soll.</summary>
        public bool Update(in MenuInput input)
        {
            if (IsReady)
            {
                IsReady = !input.Has(MenuButtons.Back);
                return false;
            }

            MenuEvent result = _list.Update(input);
            if (result.Kind == MenuEventKind.Back)
            {
                // Eine Wahl, die schon eingebaut ist (Spielstand von früher), bleibt; dann tut Zurück nichts.
                return _session.Execute(RunCommand.UndoMod(_brother)).IsDone && PlayBack();
            }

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

            return result.Entry.Id == ChipId
                ? Execute(RunCommand.BuyChip(), "buy")
                : Execute(RunCommand.ChooseMod(_brother, result.Entry.Id), "powerup");
        }

        /// <summary>Baut die Zeilen neu, weil sich Angebot oder Kasse geändert haben.</summary>
        public void Build()
        {
            // Kauft der eine, bleibt der andere auf seiner Zeile stehen.
            string selected = _list?.Selected.Id;
            _entries.Clear();
            _blocks.Clear();
            _effects.Clear();
            if (MustChoose)
            {
                foreach (string mod in Rest.OffersOf(_brother))
                {
                    _entries.Add(MenuEntry.Action(mod, ""));
                    _blocks.Add(new TextBlock());
                    _effects.Add(ModEffectText.Of(_services, _session, _brother, mod));
                }
            }
            else
            {
                _entries.Add(MenuEntry.Action(ReadyId, _services.Texts.Get("menu.rest_go_on")));
            }

            if (!_session.Run.IsChipBought)
            {
                MenuEntry chip = MenuEntry.Action(ChipId, _services.Texts.Fill("menu.rest_buy_chip", Preview.ChipPriceAtRest(_session)));
                _entries.Add(chip);
            }

            // Mit Angeboten sind die Zeilen hoch genug für die Beschreibung, sonst so hoch wie überall.
            _style.RowHeight = MustChoose ? OfferHeight : 46f;
            _list = new MenuList(_entries, new RectF(Left, Top, Width, 420f), _style,
                _entries.Exists(entry => entry.Id == selected) ? selected : null);
        }

        public void Paint(List<UiItem> ui, string otherName)
        {
            UiTexts texts = _services.Texts;
            int brother = (int)_brother;
            string playableClass = _session.Run.LoadoutOf(_brother).Class;
            ui.Add(UiItem.Panel(new RectF(Left, 84f, Width, Top - 88f), _style.Row));
            ui.Add(UiItem.Panel(new RectF(Left, 80f, Width, 4f), HudStyle.OfBrother(brother)));
            ui.Add(UiItem.Sprite(new RectF(Left, 88f, 56f, 56f), _services.Icons.Portrait(brother, playableClass), Rgba.White));
            ui.Add(UiItem.Text(new RectF(Left + 68f, 86f, 200f, 30f), texts.Get(HudStyle.NameKey(brother)), HudStyle.BigFont,
                HudStyle.OfBrother(brother)));
            ui.Add(TextFit.Line(new RectF(Left + 68f, 114f, Width - 68f, 28f), Headline(), HudStyle.NormalFont, HudStyle.Text));
            if (IsReady)
            {
                ui.Add(UiItem.Panel(new RectF(Left, 222f, Width, 106f), _style.Row));
                ui.Add(UiItem.Text(new RectF(Left, 230f, Width, 60f), texts.Get("menu.rest_done"), 30f, HudStyle.Good, UiAlign.Center));
                ui.Add(TextFit.Line(new RectF(Left, 290f, Width, 30f), texts.Fill("menu.rest_wait", "other", otherName),
                    HudStyle.NormalFont, HudStyle.Dim, UiAlign.Center));
                return;
            }

            _list.Paint(ui);
            for (int i = 0; i < _blocks.Count; i++)
            {
                PaintOffer(ui, _list.RowRect(i), _entries[i].Id, _blocks[i], _effects[i]);
            }

            if (Rest.ChosenOf(_brother).Length > 0)
            {
                bool isPad = _services.Seats.Device(brother) == SeatDevice.Gamepad;
                InputSource back = isPad ? InputSource.Of(PadButtons.B) : InputSource.Of(GameKey.Escape);
                var place = new RectF(Left, 260f, Width, 30f);
                ui.Add(UiItem.Panel(place, _style.Row));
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

        private void PaintOffer(List<UiItem> ui, RectF row, string mod, TextBlock block, string effect)
        {
            Core.Defs.ModDef def = _services.Content.Mods[mod];
            ui.Add(UiItem.Sprite(new RectF(row.X + 14f, row.Center.Y - IconSize * 0.5f, IconSize, IconSize), _services.Icons.Of(mod),
                Rgba.White));
            var text = new RectF(row.X + 68f, row.Y + 5f, row.Width - 80f, 22f);
            ui.Add(TextFit.Line(text, def.Name, HudStyle.NormalFont + 1f, HudStyle.Cyan));
            float nameWidth = TextFit.Width(def.Name, HudStyle.NormalFont + 1f) + 16f;
            if (effect.Length > 0)
            {
                ui.Add(TextFit.Line(new RectF(text.X + nameWidth, text.Y, text.Width - nameWidth, text.Height), effect,
                    HudStyle.SmallFont + 1f, HudStyle.Amber, UiAlign.Right));
            }

            block.Paint(ui, def.Description, new RectF(text.X, row.Y + 27f, text.Width, row.Height - 29f), HudStyle.SmallFont,
                HudStyle.Text);
        }
    }
}
