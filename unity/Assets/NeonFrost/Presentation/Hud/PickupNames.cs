using NeonFrost.Core.Content;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Nennt Funde beim Namen, gleich für die Aktionszeile und für die Meldung nach dem Aufheben.</summary>
    public sealed class PickupNames
    {
        private readonly ContentDb _content;
        private readonly UiTexts _texts;

        public PickupNames(ContentDb content, UiTexts texts)
        {
            _content = content;
            _texts = texts;
        }

        /// <summary>Name dessen, was hier liegt, auch welches Implantat.</summary>
        public string Of(Pickup pickup)
        {
            return pickup.Item == PickupKeys.Mod && _content.Mods.Contains(pickup.Mod) ? _content.Mods[pickup.Mod].Name : Of(pickup.Item);
        }

        /// <summary>Was der Fund tut, aus seiner Datei; null bei Munition, Credits und Datenchips.</summary>
        public string DescriptionOf(Pickup pickup)
        {
            return pickup.Item == PickupKeys.Mod
                ? _content.Mods.Contains(pickup.Mod) ? _content.Mods[pickup.Mod].Description : null
                : DescriptionOf(pickup.Item);
        }

        /// <summary>Beschreibung einer Waffe oder eines Items; null bei allem anderen.</summary>
        public string DescriptionOf(string item)
        {
            return _content.Weapons.Contains(item) ? _content.Weapons[item].Description
                : _content.Items.Contains(item) ? _content.Items[item].Description
                : null;
        }

        /// <summary>Name zu einer Kennung; null bei Implantaten (sie melden sich selbst) und bei Unbekanntem.</summary>
        public string Of(string item)
        {
            switch (item)
            {
                case PickupKeys.Ammo: return _texts.Get("hud.ammo");
                case PickupKeys.Credits: return _texts.Get("hud.credits_name");
                case PickupKeys.DataChip: return _texts.Get("hud.datachip");
                case PickupKeys.Mod: return null;
            }

            return _content.Weapons.Contains(item) ? _content.Weapons[item].Name
                : _content.Items.Contains(item) ? _content.Items[item].Name
                : null;
        }
    }
}
