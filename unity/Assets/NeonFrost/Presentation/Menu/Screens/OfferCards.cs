using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeigt die angebotenen Implantate eines Bruders als Karten nebeneinander und merkt sich, welche gewählt ist. Links und
    /// rechts blättern; was eine Wahl bewirkt, entscheidet RestColumn.
    /// </summary>
    internal sealed class OfferCards
    {
        public const float Height = 238f;

        private const float Gap = 12f;
        private const float Lift = 6f;
        private const float Margin = 10f;
        private const float IconSize = 56f;
        private const float EffectSize = 12f;

        private readonly ScreenServices _services;
        private readonly RectF _area;
        private readonly List<string> _mods = new List<string>();
        private readonly List<string> _effects = new List<string>();
        private readonly List<TextBlock> _blocks = new List<TextBlock>();
        private readonly List<TextBlock> _effectBlocks = new List<TextBlock>();

        public OfferCards(ScreenServices services, RectF area)
        {
            _services = services;
            _area = area;
        }

        public int Count => _mods.Count;
        public int Selected { get; private set; }
        public string SelectedMod => _mods[Selected];

        public void Clear()
        {
            _mods.Clear();
            _effects.Clear();
        }

        /// <param name="effect">Was sich bei diesem Bruder ändert; leer, wenn es dafür keine Zahl gibt.</param>
        public void Add(string mod, string effect)
        {
            _mods.Add(mod);
            _effects.Add(effect);
            if (_blocks.Count < _mods.Count)
            {
                _blocks.Add(new TextBlock());
                _effectBlocks.Add(new TextBlock());
            }

            Selected = System.Math.Min(Selected, _mods.Count - 1);
        }

        /// <summary>Blättert mit Umlauf und wählt mit der Maus; Activated meldet die Bestätigung.</summary>
        public MenuEventKind Update(in MenuInput input)
        {
            int pointed = input.HasPointer && (input.PointerMoved || input.PointerClicked) ? CardAt(input.Pointer) : -1;
            if (input.Has(MenuButtons.Confirm) || (pointed >= 0 && input.PointerClicked))
            {
                Selected = pointed >= 0 && input.PointerClicked ? pointed : Selected;
                return MenuEventKind.Activated;
            }

            int turn = (input.Has(MenuButtons.Right) ? 1 : 0) - (input.Has(MenuButtons.Left) ? 1 : 0);
            int next = pointed >= 0 ? pointed : (Selected + turn + _mods.Count) % _mods.Count;
            bool hasMoved = next != Selected;
            Selected = next;
            return hasMoved ? MenuEventKind.Moved : MenuEventKind.None;
        }

        /// <summary>Karte unter dem Zeiger oder -1.</summary>
        public int CardAt(Vec2 pointer)
        {
            for (int i = 0; i < _mods.Count; i++)
            {
                if (CardOf(i).Contains(pointer))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <param name="chosen">Schon gewähltes Implantat; leer, solange noch geblättert wird.</param>
        /// <param name="hasFocus">Falsch, wenn die Auswahl gerade unter den Karten steht.</param>
        public void Paint(List<UiItem> ui, string chosen, bool hasFocus)
        {
            for (int i = 0; i < _mods.Count; i++)
            {
                bool isChosen = _mods[i] == chosen;
                bool isMarked = isChosen || (chosen.Length == 0 && hasFocus && i == Selected);
                RectF card = CardOf(i);
                if (isMarked)
                {
                    card = new RectF(card.X, card.Y - Lift, card.Width, card.Height + Lift);
                }

                // Verblassen soll nur die Karte; ohne eigenen Grund läse man ihren Text über den Fenstern der Stadt.
                ui.Add(UiItem.Panel(card, new Rgba(9, 12, 26, 225)));
                int from = ui.Count;
                PaintCard(ui, card, i, isMarked, isChosen);
                if (chosen.Length > 0 && !isChosen)
                {
                    HudStyle.Fade(ui, from, 0.45f);
                }
            }
        }

        private RectF CardOf(int index)
        {
            float width = (_area.Width - Gap * 2f) / 3f;
            float left = _area.X + (_area.Width - _mods.Count * width - (_mods.Count - 1) * Gap) * 0.5f;
            return new RectF(left + index * (width + Gap), _area.Y, width, _area.Height);
        }

        private void PaintCard(List<UiItem> ui, RectF card, int index, bool isMarked, bool isChosen)
        {
            ModDef mod = _services.Content.Mods[_mods[index]];
            var color = new Rgba(mod.Color.R, mod.Color.G, mod.Color.B);
            NeonFrame.Box(ui, _services.Icons, card, isChosen ? HudStyle.Good : isMarked ? HudStyle.Cyan : HudStyle.Dim.Faded(0.6f));
            if (isMarked)
            {
                Rgba bar = isChosen ? HudStyle.Good : HudStyle.Cyan;
                ui.Add(UiItem.Panel(new RectF(card.X, card.Bottom - 4f, card.Width, 4f), bar));
            }

            float width = card.Width - Margin * 2f;
            ui.Add(UiItem.Sprite(new RectF(card.Center.X - IconSize * 0.5f, card.Y + 12f, IconSize, IconSize),
                _services.Icons.Of(mod.Id), Rgba.White));
            ui.Add(TextFit.Line(new RectF(card.X + Margin, card.Y + 72f, width, 24f), mod.Name, HudStyle.NormalFont, color,
                UiAlign.Center, isBold: true));
            ui.Add(UiItem.Panel(new RectF(card.Center.X - 40f, card.Y + 97f, 80f, 1f), color.Faded(0.5f)));
            _blocks[index].Paint(ui, mod.Description, new RectF(card.X + Margin, card.Y + 102f, width, 90f), HudStyle.SmallFont,
                HudStyle.Text, UiAlign.Center);
            if (isChosen)
            {
                ui.Add(TextFit.Line(new RectF(card.X + Margin, card.Bottom - 28f, width, 22f), _services.Texts.Get("menu.rest_picked"),
                    HudStyle.NormalFont, HudStyle.Good, UiAlign.Center, isBold: true));
            }
            else if (_effects[index].Length > 0)
            {
                float height = _effectBlocks[index].Fit(_effects[index], width, EffectSize);
                _effectBlocks[index].PaintFitted(ui, new RectF(card.X + Margin, card.Bottom - 8f - height, width, height), HudStyle.Amber,
                    UiAlign.Center);
            }
        }
    }
}
