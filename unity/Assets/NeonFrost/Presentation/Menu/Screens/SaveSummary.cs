using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Beschreibt einen Spielstand in wenigen Zeilen, damit niemand den falschen Lauf fortsetzt oder überschreibt.</summary>
    internal sealed class SaveSummary
    {
        private const string Comma = ", ";

        private readonly ContentDb _content;
        private readonly UiTexts _texts;
        private readonly SaveGame _save;

        public SaveSummary(ScreenServices services, SaveGame save)
        {
            _content = services.Content;
            _texts = services.Texts;
            _save = save;
        }

        /// <summary>"Ebene 3: Neonmarkt".</summary>
        public string Place => _texts.Fill("menu.continue_info", "n", _texts.Number(_save.Floor), "name",
            _content.Floors.All[_save.Floor - 1].Name);

        /// <summary>"Kai (Brecher), Milo (Kurier)".</summary>
        public string Names
        {
            get
            {
                var names = new List<string>();
                foreach (SavedBrother brother in _save.Brothers)
                {
                    names.Add(NameOf(brother));
                }

                return string.Join(Comma, names);
            }
        }

        /// <summary>Spielzeit, Credits und Klon-Chips.</summary>
        public string Purse => UiNumbers.Time(_texts, _save.PlaySeconds) + Comma + _texts.Fill("menu.save_credits", _save.Credits)
            + Comma + _texts.Fill("menu.save_chips", _save.Chips);

        /// <summary>Alles, was beim Überschreiben verloren geht: eine Zeile für den Lauf, eine je Bruder.</summary>
        public string Everything()
        {
            var lines = new List<string>
            {
                Place + Comma + Purse + Comma + _texts.Fill("menu.save_kills", _save.Kills)
            };
            foreach (SavedBrother brother in _save.Brothers)
            {
                lines.Add(NameOf(brother) + ": " + HealthOf(brother) + Comma + ImplantsOf(brother) + Comma + WeaponsOf(brother));
            }

            return string.Join("\n", lines);
        }

        /// <summary>Für die Karte beim Fortsetzen: Leben, Schild, Implantate, Waffen und Items eines Bruders.</summary>
        public string CardOf(SavedBrother brother)
        {
            var lines = new List<string>
            {
                HealthOf(brother) + Comma + _texts.Fill("menu.save_start", UiRound(brother.StartHealth)),
                ImplantsOf(brother) + (brother.Loadout.Shield >= 1f
                    ? Comma + _texts.Fill("menu.save_shield", UiRound(brother.Loadout.Shield)) : ""),
                WeaponsOf(brother)
            };
            var items = new List<string>();
            foreach (ItemStack stack in brother.Loadout.Items)
            {
                string name = _content.Items[stack.Item].Name;
                items.Add(stack.Count > 1 ? _texts.Fill("menu.stat_times", "name", name, "n", _texts.Number(stack.Count)) : name);
            }

            if (items.Count > 0)
            {
                lines.Add(_texts.Get("menu.start_gear").Replace("{text}", string.Join(Comma, items)));
            }

            return string.Join("\n", lines);
        }

        /// <summary>Beschreibung eines Bruders oder null, wenn er im Spielstand fehlt.</summary>
        public SavedBrother Find(BrotherId brother)
        {
            foreach (SavedBrother candidate in _save.Brothers)
            {
                if (candidate.Brother == brother)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static int UiRound(float value)
        {
            return (int)System.MathF.Ceiling(value);
        }

        private string NameOf(SavedBrother brother)
        {
            return _texts.Fill("menu.save_brother", "name", _texts.Get(HudStyle.NameKey((int)brother.Brother)), "text",
                _content.Classes[brother.Loadout.Class].Name);
        }

        private string HealthOf(SavedBrother brother)
        {
            return _texts.Fill("menu.save_health", UiRound(brother.Health), UiRound(brother.MaxHealth));
        }

        private string ImplantsOf(SavedBrother brother)
        {
            return _texts.Fill("menu.save_implants", brother.Loadout.Mods.Count);
        }

        private string WeaponsOf(SavedBrother brother)
        {
            var names = new List<string>();
            foreach (LoadoutGun gun in brother.Loadout.Guns)
            {
                names.Add(_content.Weapons[gun.Weapon].Name);
            }

            names.Add(_content.Weapons[brother.Loadout.Melee].Name);
            return string.Join(Comma, names);
        }
    }
}
