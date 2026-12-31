using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeichnet die Heldenwahl: je Bruder eine Karte mit Bild, Klasse, Fähigkeit und den Tasten seines Geräts.</summary>
    internal sealed class SelectPainter
    {
        private const float CardWidth = 560f;
        private const float CardHeight = 560f;
        private const float CardTop = 96f;
        private const float ArrowWidth = 70f;
        private const float ArrowTop = 30f;
        private const float ArrowHeight = 190f;

        private readonly ScreenServices _services;
        private readonly TextBlock[] _ability = { new TextBlock(), new TextBlock() };
        private readonly TextBlock[] _passive = { new TextBlock(), new TextBlock() };
        private readonly TextBlock[] _gear = { new TextBlock(), new TextBlock() };
        private readonly string[] _gearTexts = new string[DeviceSeats.BrotherCount];
        private readonly ClassDef[] _gearClass = new ClassDef[DeviceSeats.BrotherCount];

        public SelectPainter(ScreenServices services)
        {
            _services = services;
        }

        public static RectF CardOf(int brother)
        {
            return new RectF(brother == 0 ? 60f : 660f, CardTop, CardWidth, CardHeight);
        }

        /// <summary>Karte unter dem Mauszeiger oder -1.</summary>
        public static int CardAt(Vec2 pointer)
        {
            return CardOf(0).Contains(pointer) ? 0 : CardOf(1).Contains(pointer) ? 1 : -1;
        }

        /// <summary>-1 oder 1, wenn der Zeiger auf einem der beiden Pfeile neben dem Bild steht; sonst 0.</summary>
        public static int TurnAt(int brother, Vec2 pointer)
        {
            return ArrowOf(brother, false).Contains(pointer) ? -1 : ArrowOf(brother, true).Contains(pointer) ? 1 : 0;
        }

        public void Paint(List<UiItem> ui, HeroCard[] cards, bool isStarting)
        {
            UiTexts texts = _services.Texts;
            ScreenArt.Backdrop(ui, _services.Icons, 170);
            ScreenArt.Title(ui, texts.Get(cards[0].IsFixed ? "menu.resume_title" : "menu.select_title"));
            foreach (HeroCard card in cards)
            {
                if (card.IsNeeded)
                {
                    PaintCard(ui, card, cards[1 - card.Brother]);
                }
            }

            if (isStarting)
            {
                ScreenArt.Footer(ui, texts.Get("menu.starting"), HudStyle.Good);
            }
        }

        private static RectF ArrowOf(int brother, bool isRight)
        {
            RectF card = CardOf(brother);
            return new RectF(isRight ? card.Right - ArrowWidth : card.X, card.Y + ArrowTop, ArrowWidth, ArrowHeight);
        }

        private void PaintCard(List<UiItem> ui, HeroCard card, HeroCard other)
        {
            int brother = card.Brother;
            UiTexts texts = _services.Texts;
            RectF area = CardOf(brother);
            Rgba color = HudStyle.OfBrother(brother);
            bool hasDevice = _services.Seats.Device(brother) != SeatDevice.None;
            ui.Add(UiItem.Panel(area, new Rgba(12, 16, 32, 225)));
            ui.Add(UiItem.Panel(new RectF(area.X, area.Y, area.Width, 4f), color));
            ui.Add(UiItem.Sprite(new RectF(area.Center.X - 64f, area.Y + 48f, 128f, 128f), _services.Icons.Portrait(brother, card.Class.Id),
                hasDevice ? Rgba.White : new Rgba(120, 120, 140)));
            Line(ui, area, 8f, 34f, texts.Get(HudStyle.NameKey(brother)), 26f, color);
            Line(ui, area, 182f, 32f, card.Class.Name, 24f, HudStyle.Text);
            if (hasDevice && !card.IsFixed && !card.IsReady)
            {
                ui.Add(UiItem.Text(ArrowOf(brother, false), "<", 40f, HudStyle.Cyan, UiAlign.Center));
                ui.Add(UiItem.Text(ArrowOf(brother, true), ">", 40f, HudStyle.Cyan, UiAlign.Center));
            }

            PaintClass(ui, area, card);
            PaintState(ui, area, card, other, hasDevice);
        }

        private void PaintClass(List<UiItem> ui, RectF area, HeroCard card)
        {
            UiTexts texts = _services.Texts;
            ClassDef playable = card.Class;
            int brother = card.Brother;
            var body = new RectF(area.X + 24f, area.Y + 250f, area.Width - 48f, 200f);
            Line(ui, area, 216f, 24f, texts.Fill("menu.class_stats", (int)playable.Health, (int)playable.SpeedPxPerSecond),
                HudStyle.NormalFont, HudStyle.Dim);
            if (card.SavedText != null)
            {
                _gear[brother].Paint(ui, card.SavedText, body, HudStyle.NormalFont, HudStyle.Text);
                return;
            }

            string ability = texts.Fill("menu.ability", "name", playable.AbilityName, "n",
                UiNumbers.Short(playable.AbilityCooldownSeconds));
            ui.Add(TextFit.Line(new RectF(body.X, body.Y, body.Width, 24f), ability, HudStyle.NormalFont + 2f, HudStyle.Cyan));
            float bottom = _ability[brother].Paint(ui, playable.AbilityDescription,
                new RectF(body.X, body.Y + 26f, body.Width, 90f), 15f, HudStyle.Text);
            bottom = _passive[brother].Paint(ui, texts.Fill("menu.passive", "text", playable.PassiveDescription),
                new RectF(body.X, bottom + 6f, body.Width, 80f), 15f, HudStyle.Dim);
            _gear[brother].Paint(ui, GearOf(brother, playable), new RectF(body.X, bottom + 6f, body.Width, 40f), 15f, HudStyle.Dim);
        }

        private void PaintState(List<UiItem> ui, RectF area, HeroCard card, HeroCard other, bool hasDevice)
        {
            UiTexts texts = _services.Texts;
            bool isPad = _services.Seats.Device(card.Brother) == SeatDevice.Gamepad;
            float top = area.Height - 76f;
            if (!hasDevice)
            {
                Line(ui, area, top + 20f, 30f, texts.Fill("menu.join", "key", MenuKey(true) + " / " + MenuKey(false)),
                    HudStyle.NormalFont + 2f, HudStyle.Amber);
                return;
            }

            if (card.IsReady)
            {
                Line(ui, area, top, 34f, texts.Get("menu.is_ready"), 26f, HudStyle.Good);
                bool canPlaySolo = !card.IsFixed && _services.Seats.Device(other.Brother) == SeatDevice.None;
                string hint = canPlaySolo
                    ? texts.Fill("menu.solo_hint", "key", MenuKey(isPad), "other", texts.Get(HudStyle.NameKey(other.Brother)))
                    : texts.Fill("menu.ready_hint", "key", BackKey(isPad));
                Line(ui, area, top + 38f, 26f, hint, HudStyle.NormalFont, HudStyle.Dim);
                return;
            }

            Line(ui, area, top, 28f, texts.Get(isPad ? "menu.device_pad" : "menu.device_keyboard"), HudStyle.NormalFont + 2f,
                HudStyle.OfBrother(card.Brother));
            Line(ui, area, top + 34f, 26f, texts.Fill("menu.choose_class", "key", MenuKey(isPad)), HudStyle.NormalFont, HudStyle.Dim);
        }

        private static void Line(List<UiItem> ui, RectF area, float top, float height, string text, float fontSize, Rgba color)
        {
            ui.Add(TextFit.Line(new RectF(area.X + ArrowWidth * 0.5f, area.Y + top, area.Width - ArrowWidth, height), text, fontSize,
                color, UiAlign.Center));
        }

        private string MenuKey(bool isPad)
        {
            return _services.Keys.Of(isPad ? InputSource.Of(PadButtons.A) : InputSource.Of(GameKey.Enter));
        }

        private string BackKey(bool isPad)
        {
            return _services.Keys.Of(isPad ? InputSource.Of(PadButtons.B) : InputSource.Of(GameKey.Escape));
        }

        private string GearOf(int brother, ClassDef playable)
        {
            if (_gearClass[brother] != playable)
            {
                var lines = new List<string>();
                foreach (string gun in playable.Guns)
                {
                    lines.Add(WeaponLine.Of(_services.Texts, _services.Content.Weapons[gun]));
                }

                lines.Add(WeaponLine.Of(_services.Texts, _services.Content.Weapons[playable.Melee]));
                var names = new List<string>();
                foreach (string item in playable.Items)
                {
                    names.Add(_services.Content.Items[item].Name);
                }

                if (names.Count > 0)
                {
                    lines.Add(_services.Texts.Get("menu.start_gear").Replace("{text}", string.Join(", ", names)));
                }

                _gearClass[brother] = playable;
                _gearTexts[brother] = string.Join("\n", lines);
            }

            return _gearTexts[brother];
        }
    }
}
