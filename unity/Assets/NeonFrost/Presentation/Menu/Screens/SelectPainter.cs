using System.Collections.Generic;
using NeonFrost.Core.Api;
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
        private const float ArrowWidth = 52f;
        private const float ArrowTop = 12f;
        private const float ArrowHeight = 120f;
        private const float PortraitSize = 112f;
        private const float SectionGap = 7f;

        private readonly ScreenServices _services;
        private readonly TextBlock[] _ability = { new TextBlock(), new TextBlock() };
        private readonly TextBlock[] _passive = { new TextBlock(), new TextBlock() };
        private readonly TextBlock[] _saved = { new TextBlock(), new TextBlock() };
        private readonly HeroGear[] _gear;
        private readonly ClassScale _health = new ClassScale();
        private readonly ClassScale _speed = new ClassScale();

        public SelectPainter(ScreenServices services)
        {
            _services = services;
            _gear = new[] { new HeroGear(services), new HeroGear(services) };
            foreach (ClassDef playable in services.Content.Classes.All)
            {
                _health.Include(playable.Health);
                _speed.Include(playable.SpeedPxPerSecond);
            }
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
            ScreenArt.Backdrop(ui, _services, 105);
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
            RectF area = CardOf(brother);
            Rgba color = HudStyle.OfBrother(brother);
            bool hasDevice = _services.Seats.Device(brother) != SeatDevice.None;
            NeonFrame.Box(ui, _services.Icons, area, color);
            ui.Add(UiItem.Sprite(new RectF(area.X + 56f, area.Y + 16f, PortraitSize, PortraitSize),
                _services.Icons.Portrait(brother, card.Class.Id), hasDevice ? Rgba.White : new Rgba(120, 120, 140)));
            var text = new RectF(area.X + 186f, area.Y + 12f, area.Width - 186f - 56f, 34f);
            ui.Add(TextFit.Line(text, _services.Texts.Get(HudStyle.NameKey(brother)), 28f, color, isBold: true));
            ui.Add(TextFit.Line(new RectF(text.X, text.Y + 34f, text.Width, 30f), card.Class.Name, 23f, HudStyle.Text, isBold: true));
            PaintGauge(ui, new RectF(text.X, text.Y + 70f, text.Width, 20f), "menu.stat_health", _health.ShareOf(card.Class.Health),
                _services.Texts.Number((int)card.Class.Health), HudStyle.Good);
            PaintGauge(ui, new RectF(text.X, text.Y + 92f, text.Width, 20f), "menu.stat_speed",
                _speed.ShareOf(card.Class.SpeedPxPerSecond), _services.Texts.Fill("menu.speed_value", "n",
                UiNumbers.Short(card.Class.SpeedPxPerSecond / Sim.TilePx)), HudStyle.Cyan);
            if (hasDevice && !card.IsFixed && !card.IsReady)
            {
                PaintArrow(ui, ArrowOf(brother, false), _services.Icons.ArrowLeft);
                PaintArrow(ui, ArrowOf(brother, true), _services.Icons.ArrowRight);
            }

            PaintClass(ui, new RectF(area.X + 24f, area.Y + 142f, area.Width - 48f, 340f), card);
            PaintState(ui, area, card, other, hasDevice);
        }

        private static void PaintArrow(List<UiItem> ui, RectF field, SpriteRef arrow)
        {
            ui.Add(UiItem.Sprite(RectF.FromCenter(field.Center, 21f, 24f), arrow, HudStyle.Cyan));
        }

        private void PaintGauge(List<UiItem> ui, RectF row, string nameKey, float share, string value, Rgba color)
        {
            ui.Add(UiItem.Text(new RectF(row.X, row.Y, 56f, row.Height), _services.Texts.Get(nameKey), HudStyle.SmallFont + 1f,
                HudStyle.Dim));
            ui.Add(UiItem.Bar(new RectF(row.X + 60f, row.Y + 5f, row.Width - 134f, 10f), share, color, HudStyle.BarBack));
            ui.Add(TextFit.Line(new RectF(row.Right - 66f, row.Y, 66f, row.Height), value, HudStyle.SmallFont + 1f, HudStyle.Text,
                UiAlign.Right, isBold: true));
        }

        private void PaintClass(List<UiItem> ui, RectF body, HeroCard card)
        {
            UiTexts texts = _services.Texts;
            ClassDef playable = card.Class;
            int brother = card.Brother;
            if (card.SavedText != null)
            {
                NeonFrame.Section(ui, new RectF(body.X, body.Y, body.Width, 20f), texts.Get("menu.section_save"), HudStyle.Amber);
                _saved[brother].Paint(ui, card.SavedText, new RectF(body.X, body.Y + 26f, body.Width, 200f), HudStyle.NormalFont,
                    HudStyle.Text);
                return;
            }

            NeonFrame.Section(ui, new RectF(body.X, body.Y, body.Width, 20f), texts.Get("menu.section_ability"), HudStyle.Cyan);
            string ability = texts.Fill("menu.ability", "name", playable.AbilityName, "n",
                UiNumbers.Short(playable.AbilityCooldownSeconds));
            ui.Add(TextFit.Line(new RectF(body.X, body.Y + 20f, body.Width, 24f), ability, HudStyle.NormalFont + 1f, HudStyle.Text,
                isBold: true));
            float bottom = _ability[brother].Paint(ui, playable.AbilityDescription,
                new RectF(body.X, body.Y + 44f, body.Width, 90f), 15f, HudStyle.Dim) + SectionGap;
            NeonFrame.Section(ui, new RectF(body.X, bottom, body.Width, 20f), texts.Get("menu.section_passive"), HudStyle.Cyan);
            bottom = _passive[brother].Paint(ui, playable.PassiveDescription, new RectF(body.X, bottom + 21f, body.Width, 80f), 15f,
                HudStyle.Dim) + SectionGap;
            NeonFrame.Section(ui, new RectF(body.X, bottom, body.Width, 20f), texts.Get("menu.section_gear"), HudStyle.Cyan);
            _gear[brother].Paint(ui, new RectF(body.X, bottom + 21f, body.Width, 90f), playable);
        }

        private void PaintState(List<UiItem> ui, RectF area, HeroCard card, HeroCard other, bool hasDevice)
        {
            UiTexts texts = _services.Texts;
            bool isPad = _services.Seats.Device(card.Brother) == SeatDevice.Gamepad;
            float top = area.Height - 72f;
            var box = new RectF(area.X + 16f, area.Bottom - 74f, area.Width - 32f, 62f);
            ui.Add(UiItem.Panel(box, card.IsReady ? new Rgba(10, 40, 24, 220) : new Rgba(6, 9, 20, 160)));
            NeonFrame.Border(ui, box, card.IsReady ? HudStyle.Good : hasDevice ? HudStyle.OfBrother(card.Brother) : HudStyle.Amber);
            if (!hasDevice)
            {
                Line(ui, area, top + 14f, 30f, texts.Fill("menu.join", "key", MenuKey(true) + " / " + MenuKey(false)),
                    HudStyle.NormalFont + 2f, HudStyle.Amber);
                return;
            }

            if (card.IsReady)
            {
                Line(ui, area, top, 32f, texts.Get("menu.is_ready"), 25f, HudStyle.Good, isBold: true);
                bool canPlaySolo = !card.IsFixed && _services.Seats.Device(other.Brother) == SeatDevice.None;
                string hint = canPlaySolo
                    ? texts.Fill("menu.solo_hint", "key", MenuKey(isPad), "other", texts.Get(HudStyle.NameKey(other.Brother)))
                    : texts.Fill("menu.ready_hint", "key", BackKey(isPad));
                Line(ui, area, top + 32f, 24f, hint, HudStyle.NormalFont, HudStyle.Dim);
                return;
            }

            Line(ui, area, top, 28f, texts.Get(isPad ? "menu.device_pad" : "menu.device_keyboard"), HudStyle.NormalFont + 2f,
                HudStyle.OfBrother(card.Brother));
            Line(ui, area, top + 30f, 24f, texts.Fill("menu.choose_class", "key", MenuKey(isPad)), HudStyle.NormalFont, HudStyle.Dim);
        }

        private static void Line(List<UiItem> ui, RectF area, float top, float height, string text, float fontSize, Rgba color,
            bool isBold = false)
        {
            ui.Add(TextFit.Line(new RectF(area.X + ArrowWidth * 0.5f, area.Y + top, area.Width - ArrowWidth, height), text, fontSize,
                color, UiAlign.Center, isBold));
        }

        private string MenuKey(bool isPad)
        {
            return _services.Keys.Of(isPad ? InputSource.Of(PadButtons.A) : InputSource.Of(GameKey.Enter));
        }

        private string BackKey(bool isPad)
        {
            return _services.Keys.Of(isPad ? InputSource.Of(PadButtons.B) : InputSource.Of(GameKey.Escape));
        }
    }
}
