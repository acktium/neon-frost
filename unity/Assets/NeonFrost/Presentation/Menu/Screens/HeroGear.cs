using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeigt die Startausrüstung einer Klasse: je Waffe Bild und Werte, darunter die Items.</summary>
    internal sealed class HeroGear
    {
        private const float IconSize = 28f;
        private const float RowHeight = 30f;
        private const float FontSize = 15f;
        private const float TextLeft = IconSize + 10f;

        private readonly ScreenServices _services;
        private readonly List<string> _ids = new List<string>();
        private readonly List<string> _texts = new List<string>();
        private ClassDef _class;
        private int _weapons;

        public HeroGear(ScreenServices services)
        {
            _services = services;
        }

        /// <summary>Zeichnet ab der Oberkante von area und gibt die Unterkante zurück.</summary>
        public float Paint(List<UiItem> ui, RectF area, ClassDef playable)
        {
            if (_class != playable)
            {
                Collect(playable);
            }

            float top = area.Y;
            for (int i = 0; i < _weapons; i++)
            {
                ui.Add(UiItem.Sprite(new RectF(area.X, top + 1f, IconSize, IconSize), _services.Icons.Of(_ids[i]), Rgba.White));
                ui.Add(TextFit.Line(new RectF(area.X + TextLeft, top, area.Width - TextLeft, RowHeight), _texts[i], FontSize,
                    HudStyle.Text));
                top += RowHeight;
            }

            float left = area.X;
            for (int i = _weapons; i < _ids.Count; i++)
            {
                float width = TextFit.Width(_texts[i], FontSize) + 1f;
                if (left > area.X && left + TextLeft + width > area.Right)
                {
                    left = area.X;
                    top += RowHeight;
                }

                ui.Add(UiItem.Sprite(new RectF(left, top + 1f, IconSize, IconSize), _services.Icons.Of(_ids[i]), Rgba.White));
                ui.Add(UiItem.Text(new RectF(left + TextLeft, top, width, RowHeight), _texts[i], FontSize, HudStyle.Dim));
                left += TextLeft + width + 18f;
            }

            return _ids.Count > _weapons ? top + RowHeight : top;
        }

        private void Collect(ClassDef playable)
        {
            _class = playable;
            _ids.Clear();
            _texts.Clear();
            foreach (string gun in playable.Guns)
            {
                AddWeapon(gun);
            }

            AddWeapon(playable.Melee);
            _weapons = _ids.Count;
            foreach (string item in playable.Items)
            {
                _ids.Add(item);
                _texts.Add(_services.Content.Items[item].Name);
            }
        }

        private void AddWeapon(string id)
        {
            _ids.Add(id);
            _texts.Add(WeaponLine.Of(_services.Texts, _services.Content.Weapons[id]));
        }
    }
}
