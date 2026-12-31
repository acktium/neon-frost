using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Erklärt Ausrüstung: Was ein Bruder zum ersten Mal in der Hand hat, bekommt eine Meldung mit Beschreibung, danach
    /// genügt sein Name über dem Kasten. Auch der Wechsel von Waffe und Item steht dort. Credits schweben über der Figur.
    /// </summary>
    internal sealed class GearMessages
    {
        private readonly ContentDb _content;
        private readonly UiTexts _texts;
        private readonly PickupNames _names;
        private readonly ToastQueue _toasts;
        private readonly BrotherLines _lines;
        private readonly FirstHints _hints;

        public GearMessages(ContentDb content, UiTexts texts, ToastQueue toasts, BrotherLines lines, FirstHints hints)
        {
            _content = content;
            _texts = texts;
            _names = new PickupNames(content, texts);
            _toasts = toasts;
            _lines = lines;
            _hints = hints;
        }

        public void Read(in SimEvent simEvent, FloorState floor)
        {
            int brother = HudMessages.BrotherOf(floor, simEvent.SourceId);
            if (brother < 0)
            {
                return;
            }

            switch (simEvent.Kind)
            {
                case SimEventKind.PickedUp:
                    ShowPickup(simEvent, brother);
                    break;
                case SimEventKind.ModInstalled when _content.Mods.Contains(simEvent.Key):
                    string what = _texts.Fill("notices.first_find", "name", _content.Mods[simEvent.Key].Name, "text",
                        _content.Mods[simEvent.Key].Description);
                    _toasts.Show(_texts.Fill("notices.mod_installed", "name", _texts.Get(HudStyle.NameKey(brother)), "text", what), 2);
                    break;
                case SimEventKind.WeaponSwitched when _content.Weapons.Contains(simEvent.Key):
                    _lines.Set(brother, _content.Weapons[simEvent.Key].Name, isRefusal: false);
                    break;
                case SimEventKind.ItemSelected when _content.Items.Contains(simEvent.Key):
                    _lines.Set(brother, _texts.Fill("hud.item_selected", "name", _names.Of(simEvent.Key), "text",
                        _names.DescriptionOf(simEvent.Key)), isRefusal: false);
                    break;
            }
        }

        // Implantate melden sich mit ModInstalled selbst; Credits zeigt schon die schwebende Zahl.
        private void ShowPickup(in SimEvent simEvent, int brother)
        {
            string name = _names.Of(simEvent.Key);
            if (name == null || simEvent.Key == PickupKeys.Credits)
            {
                return;
            }

            string description = _names.DescriptionOf(simEvent.Key);
            if (description != null && _hints.MeetsFirstTime(simEvent.Key))
            {
                _toasts.Show(_texts.Fill("notices.first_find", "name", name, "text", description), 1);
                return;
            }

            // Bei einem Datenchip ist die Menge sein Wert in Credits, und den zeigt die schwebende Zahl.
            int amount = (int)MathF.Round(simEvent.Amount);
            bool isMany = amount > 1 && !_content.Weapons.Contains(simEvent.Key) && simEvent.Key != PickupKeys.DataChip;
            _lines.Set(brother, isMany
                ? _texts.Fill("hud.picked_many", "n", _texts.Number(amount), "name", name)
                : _texts.Fill("hud.picked", "name", name), isRefusal: false);
        }
    }
}
