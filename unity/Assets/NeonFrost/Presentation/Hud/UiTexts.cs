using System;
using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Gibt Texte aus Content/texts für die Anzeige heraus und setzt Laufzeit-Platzhalter ein. Fertige Sätze werden gemerkt,
    /// damit ein gleichbleibendes HUD je Bild keinen Speichermüll macht. Ein fehlender Schlüssel steht sichtbar in Klammern da.
    /// </summary>
    public sealed class UiTexts
    {
        private const int KnownNumbers = 1000;
        private const int MaxFilled = 512;

        private readonly ContentDb _content;
        private readonly string[] _numbers = new string[KnownNumbers];
        private readonly Dictionary<FilledKey, string> _filled = new Dictionary<FilledKey, string>();
        private readonly Dictionary<string, string> _missing = new Dictionary<string, string>(StringComparer.Ordinal);

        public UiTexts(ContentDb content)
        {
            _content = content;
        }

        public bool Contains(string key)
        {
            return _content.Texts.Contains(key);
        }

        /// <summary>Schlüssel zur Jahreszeit: Außerhalb des Winters geht eine Fassung mit der Endung _mild vor, wenn es sie gibt.</summary>
        public string KeyOf(string key, Season season)
        {
            string mild = season == Season.Winter ? key : key + "_mild";
            return Contains(mild) ? mild : key;
        }

        /// <summary>Erste Fassung eines Textes.</summary>
        public string Get(string key)
        {
            return Get(key, 0);
        }

        /// <summary>Bestimmte Fassung eines Textes; zu große Nummern laufen um.</summary>
        public string Get(string key, int variant)
        {
            if (!_content.Texts.Contains(key))
            {
                return Missing(key);
            }

            IReadOnlyList<string> texts = _content.Texts.All(key);
            return texts[variant % texts.Count];
        }

        /// <summary>Alle Fassungen eines Textes, zum Beispiel die Zeilen eines Gesprächs; leer, wenn es ihn nicht gibt.</summary>
        public IReadOnlyList<string> All(string key)
        {
            return _content.Texts.Contains(key) ? _content.Texts.All(key) : Array.Empty<string>();
        }

        /// <summary>Text mit {n} und {m}.</summary>
        public string Fill(string key, int n, int m = 0)
        {
            return Fill(key, "n", Number(n), "m", Number(m));
        }

        /// <summary>Text mit einem oder zwei benannten Platzhaltern.</summary>
        public string Fill(string key, string name, string value, string secondName = null, string secondValue = null)
        {
            var filledKey = new FilledKey(key, value, secondValue);
            if (_filled.TryGetValue(filledKey, out string done))
            {
                return done;
            }

            string text = Get(key).Replace("{" + name + "}", value ?? "");
            if (secondName != null)
            {
                text = text.Replace("{" + secondName + "}", secondValue ?? "");
            }

            if (_filled.Count >= MaxFilled)
            {
                _filled.Clear();
            }

            _filled.Add(filledKey, text);
            return text;
        }

        /// <summary>Ganze Zahl als Text; kleine Zahlen sind vorbereitet.</summary>
        public string Number(int value)
        {
            if (value < 0 || value >= KnownNumbers)
            {
                return value.ToString(CultureInfo.InvariantCulture);
            }

            return _numbers[value] ?? (_numbers[value] = value.ToString(CultureInfo.InvariantCulture));
        }

        private string Missing(string key)
        {
            if (!_missing.TryGetValue(key, out string shown))
            {
                shown = "[" + key + "]";
                _missing.Add(key, shown);
            }

            return shown;
        }

        /// <summary>Verbindet Schlüssel und eingesetzte Werte zu einem Nachschlagewert.</summary>
        private readonly struct FilledKey : IEquatable<FilledKey>
        {
            private readonly string _key;
            private readonly string _first;
            private readonly string _second;

            public FilledKey(string key, string first, string second)
            {
                _key = key;
                _first = first ?? "";
                _second = second ?? "";
            }

            public bool Equals(FilledKey other)
            {
                return string.Equals(_key, other._key, StringComparison.Ordinal)
                    && string.Equals(_first, other._first, StringComparison.Ordinal)
                    && string.Equals(_second, other._second, StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is FilledKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(_key, _first, _second);
            }
        }
    }
}
