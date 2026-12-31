using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>
    /// Hält alle Texte aus texts/*.json. Der Schlüssel ist Dateiname und Eintrag, zum Beispiel barks.gang;
    /// ein Eintrag hat einen oder mehrere Texte. Zahlen aus tuning sind schon eingesetzt.
    /// </summary>
    public sealed class TextTable
    {
        private readonly Dictionary<string, IReadOnlyList<string>> byKey =
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

        private readonly List<string> keys = new List<string>();

        /// <summary>Alle Schlüssel in der Reihenfolge der Dateien.</summary>
        public IReadOnlyList<string> Keys => keys;

        public bool Contains(string key)
        {
            return byKey.ContainsKey(key);
        }

        /// <summary>Alle Texte eines Eintrags; ein unbekannter Schlüssel ist ein Programmierfehler.</summary>
        public IReadOnlyList<string> All(string key)
        {
            return byKey.TryGetValue(key, out IReadOnlyList<string> texts)
                ? texts
                : throw new KeyNotFoundException("Text \"" + key + "\" gibt es nicht."
                    + (Suggestion.Find(key, keys) is string near ? " Meintest du \"" + near + "\"?" : ""));
        }

        /// <summary>Der einzige Text eines Eintrags.</summary>
        public string One(string key)
        {
            IReadOnlyList<string> texts = All(key);
            return texts.Count == 1
                ? texts[0]
                : throw new InvalidOperationException("Text \"" + key + "\" hat " + texts.Count + " Fassungen; nimm All.");
        }

        /// <summary>Liest eine Themendatei; tuningNumbers füllt Platzhalter wie {combat.burnSeconds}.</summary>
        internal void Read(FieldReader r, string theme, IReadOnlyDictionary<string, object> tuningNumbers)
        {
            var placeholders = new Placeholders(tuningNumbers);
            foreach (string name in r.TextListOr("runtimePlaceholders", 0, 20, Array.Empty<string>(),
                "Platzhalter, die erst das Spiel füllt"))
            {
                placeholders.WithRuntime(name);
            }

            foreach (TextEntry entry in r.TextListMap("entries", 1, 1000, "Einträge dieses Themas; je Eintrag eine Liste von Fassungen"))
            {
                var filled = new List<string>();
                foreach (string text in entry.Texts)
                {
                    filled.Add(TextTemplate.Fill(text, placeholders, r.File, entry.Line, "entries." + entry.Name,
                        r.Context.Problems));
                }

                string key = theme + "." + entry.Name;
                byKey[key] = filled;
                keys.Add(key);
            }
        }
    }
}
