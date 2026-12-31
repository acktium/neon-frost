using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Sagt vor dem Zugreifen, was es bringt und was es kostet: bei Funden und Waren ihre Beschreibung und welche Waffe dafür
    /// liegen bleibt, bei Geräten und Diensten den Eintrag "..._detail" neben ihrer Beschriftung, falls es einen gibt.
    /// </summary>
    internal sealed class PromptDetails
    {
        private const string Suffix = "_detail";

        private readonly UiTexts _texts;
        private readonly PickupNames _pickups;

        // Zu jeder Beschriftung der Schlüssel ihrer Erklärung oder null; je Bild entsteht so kein neuer Text.
        private readonly Dictionary<string, string> _keys = new Dictionary<string, string>(StringComparer.Ordinal);

        public PromptDetails(UiTexts texts, PickupNames pickups)
        {
            _texts = texts;
            _pickups = pickups;
        }

        /// <summary>Erklärung zum Ziel der Aktionstaste; null, wenn die Beschriftung schon alles sagt.</summary>
        public string Of(GameSession session, Player player, in InteractionPreview preview)
        {
            if (preview.TextKey.Length == 0)
            {
                Pickup pickup = session.Floor.FindPickup(preview.TargetId);
                return pickup == null ? null : OfPickup(session, player, pickup);
            }

            // Steht statt der Beschriftung nur der Hinderungsgrund da, erklärt auch hier nichts mehr das Angebot.
            string key = preview.Refusal.Length > 0 && preview.PriceCredits <= 0 ? null : KeyOf(preview.TextKey);
            return key == null ? null : _texts.Fill(key, preview.Count, preview.Reward);
        }

        private string OfPickup(GameSession session, Player player, Pickup pickup)
        {
            string text = _pickups.DescriptionOf(pickup);
            WeaponDef replaced = PickupPreview.ReplacedWeapon(session, player, pickup);
            if (replaced != null)
            {
                return _texts.Fill("hud.prompt_replaces", "name", replaced.Name, "text", text);
            }

            ModDef lost = pickup.Item == PickupKeys.Mod ? PickupPreview.ModLostByBuying(session, pickup) : null;
            return lost == null ? text : _texts.Fill("hud.prompt_doc", "text", text, "name", lost.Name);
        }

        private string KeyOf(string textKey)
        {
            if (!_keys.TryGetValue(textKey, out string key))
            {
                key = _texts.Contains(textKey + Suffix) ? textKey + Suffix : null;
                _keys.Add(textKey, key);
            }

            return key;
        }
    }
}
