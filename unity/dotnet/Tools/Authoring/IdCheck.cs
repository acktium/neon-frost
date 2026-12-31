using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>Prüft eine neue Kennung: Schreibweise und ob sie noch frei ist.</summary>
    internal static class IdCheck
    {
        private static readonly Regex Shape = new Regex("^[a-z][a-z0-9]*(?:_[a-z0-9]+)*$", RegexOptions.CultureInvariant);

        // Diese Wörter stehen im Spiel schon für lose Funde.
        private static readonly IReadOnlyList<string> Reserved = new[] { "ammo", "credits", "datachip", "mod" };

        // Kein Wörterbuch, nur die naheliegenden Fehlgriffe.
        private static readonly IReadOnlyList<string> GermanParts = new[]
        {
            "gewehr", "schwert", "messer", "waffe", "gegner", "schnee", "feuer", "geschenk", "trank", "karte", "auftrag", "hund",
            "roboter", "polizist", "neu", "stark", "schnell", "gross", "klein"
        };

        // ae, oe, ue mitten im Wort stehen meist für ä, ö, ü; am Wortende (blue, shoe) und nach q (quest) sind sie englisch.
        private static readonly Regex Umlaut = new Regex("(?<!q)(?:ae|oe|ue)[bcdfghjklmnpstvwxz]|(?<!q)uer", RegexOptions.CultureInvariant);

        // Englische Wörter, die das Muster sonst träfe.
        private static readonly IReadOnlyList<string> English = new[] { "blues", "cruel", "duel", "fuel", "goes", "guest", "hoes", "poet",
            "shoes", "toes" };

        /// <summary>Grund, warum die Kennung nicht geht, samt Lösung; null, wenn sie in Ordnung ist.</summary>
        public static string Refusal(string contentFolder, ContentKind kind, string id)
        {
            if (!Shape.IsMatch(id))
            {
                return "\"" + id + "\" geht nicht als Kennung. Erlaubt sind kleine Buchstaben a bis z, Ziffern und _, vorn ein Buchstabe. "
                    + "Beispiel: ice_rifle. Den deutschen Namen trägst du in der Datei bei name ein.";
            }

            foreach (string folder in SharedFolders(kind))
            {
                if (File.Exists(Path.Combine(contentFolder, folder, id + ".json")))
                {
                    return "\"" + id + "\" gibt es schon: Content/" + folder + "/" + id + ".json. Wähle eine andere Kennung.";
                }
            }

            bool isPickup = kind.Folder == ContentKinds.Weapons || kind.Folder == ContentKinds.Items;
            foreach (string word in Reserved)
            {
                if (isPickup && word == id)
                {
                    return "\"" + id + "\" ist im Spiel schon vergeben. Wähle eine andere Kennung.";
                }
            }

            return null;
        }

        /// <summary>Hinweis, wenn die Kennung deutsch klingt; sonst null. Nur ein Hinweis: Sie funktioniert trotzdem.</summary>
        public static string GermanHint(string id)
        {
            foreach (string part in id.Split('_'))
            {
                if (IsGerman(part))
                {
                    return "Hinweis: \"" + id + "\" klingt deutsch. Kennungen sind hier englisch; jetzt lässt sie "
                        + "sich noch leicht ändern.";
                }
            }

            return null;
        }

        private static bool IsGerman(string part)
        {
            foreach (string word in English)
            {
                if (part.StartsWith(word, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            foreach (string word in GermanParts)
            {
                if (part.StartsWith(word, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return Umlaut.IsMatch(part);
        }

        // Funde und Figuren teilen sich je einen Namensraum: Verweise auf sie nennen nicht, was von beiden gemeint ist.
        private static IReadOnlyList<string> SharedFolders(ContentKind kind)
        {
            switch (kind.Folder)
            {
                case ContentKinds.Weapons:
                case ContentKinds.Items:
                    return new[] { ContentKinds.Weapons, ContentKinds.Items };
                case ContentKinds.Enemies:
                case ContentKinds.Bosses:
                    return new[] { ContentKinds.Enemies, ContentKinds.Bosses };
                default:
                    return new[] { kind.Folder };
            }
        }
    }
}
