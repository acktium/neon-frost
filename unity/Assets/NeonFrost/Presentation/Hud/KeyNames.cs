using System;
using System.Collections.Generic;
using System.Text;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Nennt Tasten so, wie die Brüder sie sehen: Namen aus texts/keys.json, Belegung aus den Einstellungen.
    /// Füllt auch Platzhalter mit der Taste des Geräts, das der Bruder gerade hat: {key:interact} mit ihrem Namen,
    /// {hold:interact} mit "E halten" oder, wer Antippen gewählt hat, "E drücken".
    /// </summary>
    public sealed class KeyNames
    {
        private const string Prefix = "keys.";
        private const string KeyMarker = "{key:";
        private const string HoldMarker = "{hold:";

        private readonly UiTexts _texts;
        private readonly AppSettings _settings;
        private readonly Dictionary<InputSource, string> _names = new Dictionary<InputSource, string>();
        private readonly Dictionary<string, string>[] _hints =
        {
            new Dictionary<string, string>(StringComparer.Ordinal), new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal)
        };

        private int _seenVersion = -1;

        public KeyNames(UiTexts texts, AppSettings settings)
        {
            _texts = texts;
            _settings = settings;
        }

        /// <summary>Name einer einzelnen Taste.</summary>
        public string Of(InputSource source)
        {
            if (!_names.TryGetValue(source, out string name))
            {
                name = Find(source);
                _names.Add(source, name);
            }

            return name;
        }

        /// <summary>Name der Taste, die diese Handlung auf diesem Gerät auslöst.</summary>
        public string Of(DeviceKind device, GameAction action)
        {
            InputSource primary = _settings.Bindings.Primary(device, action);
            return Of(primary.Kind == SourceKind.None ? _settings.Bindings.Fixed(device, action) : primary);
        }

        /// <summary>Was man mit dieser Taste für eine lange Handlung tut: "E halten" oder, beim Antippen, "E drücken".</summary>
        public string HoldOf(DeviceKind device, GameAction action)
        {
            return ToHold(Of(device, action));
        }

        /// <summary>Setzt in einem Text für einen Bruder alle Tastennamen ein.</summary>
        public string Fill(string text, DeviceKind device)
        {
            return FillInto((int)device, text);
        }

        /// <summary>Setzt die Tastennamen beider Geräte ein ("E / A"), für Texte, die beide Brüder lesen.</summary>
        public string FillShared(string text)
        {
            return FillInto(_hints.Length - 1, text);
        }

        /// <summary>Textschlüssel einer Handlung, zum Beispiel menu.action_use_item.</summary>
        public static string ActionKey(GameAction action)
        {
            return "menu.action_" + SnakeCase(action.ToString());
        }

        /// <summary>Textschlüssel einer Taste; numbers ist die Zahl für {n} oder -1.</summary>
        internal static string TextKey(InputSource source, out int number)
        {
            number = -1;
            switch (source.Kind)
            {
                case SourceKind.Key:
                    return Prefix + KeyEntry(source.Key, out number);
                case SourceKind.Mouse:
                    return Prefix + "mouse_" + SnakeCase(source.MouseButton.ToString());
                case SourceKind.Pad:
                    return Prefix + "pad_" + SnakeCase(source.PadButton.ToString());
                default:
                    return Prefix + "none";
            }
        }

        private static string KeyEntry(GameKey key, out int number)
        {
            number = -1;
            if (key >= GameKey.Digit0 && key <= GameKey.Digit9)
            {
                number = key - GameKey.Digit0;
                return "digit";
            }

            if (key >= GameKey.Numpad0 && key <= GameKey.Numpad9)
            {
                number = key - GameKey.Numpad0;
                return "numpad";
            }

            if (key >= GameKey.F1 && key <= GameKey.F12)
            {
                number = key - GameKey.F1 + 1;
                return "function";
            }

            // "Pos1" heißt so, wie es auf der Taste steht.
            number = key == GameKey.Home ? 1 : -1;
            return SnakeCase(key.ToString());
        }

        private static string SnakeCase(string name)
        {
            var text = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (char.IsUpper(name[i]) && i > 0)
                {
                    text.Append('_');
                }

                text.Append(char.ToLowerInvariant(name[i]));
            }

            return text.ToString();
        }

        private string Find(InputSource source)
        {
            if (source.Kind == SourceKind.Key && source.Key >= GameKey.A && source.Key <= GameKey.Z)
            {
                return source.Key.ToString();
            }

            string key = TextKey(source, out int number);
            return number >= 0 ? _texts.Fill(key, number) : _texts.Get(key);
        }

        private string FillInto(int slot, string text)
        {
            if (NextMarker(text, 0, out _) < 0)
            {
                return text;
            }

            if (_seenVersion != _settings.Version)
            {
                _seenVersion = _settings.Version;
                foreach (Dictionary<string, string> hints in _hints)
                {
                    hints.Clear();
                }
            }

            if (!_hints[slot].TryGetValue(text, out string filled))
            {
                filled = Replace(text, slot);
                _hints[slot].Add(text, filled);
            }

            return filled;
        }

        private string Replace(string text, int slot)
        {
            var result = new StringBuilder(text.Length);
            int at = 0;
            while (at < text.Length)
            {
                int start = NextMarker(text, at, out string marker);
                int end = start < 0 ? -1 : text.IndexOf('}', start);
                if (end < 0)
                {
                    return result.Append(text, at, text.Length - at).ToString();
                }

                result.Append(text, at, start - at);
                string name = text.Substring(start + marker.Length, end - start - marker.Length);
                string shown = Enum.TryParse(name, true, out GameAction action) ? NameFor(slot, action) : "[" + name + "]";
                result.Append(marker == HoldMarker ? ToHold(shown) : shown);
                at = end + 1;
            }

            return result.ToString();
        }

        // Erster Platzhalter ab dieser Stelle; -1 ohne.
        private static int NextMarker(string text, int from, out string marker)
        {
            int key = text.IndexOf(KeyMarker, from, StringComparison.Ordinal);
            int hold = text.IndexOf(HoldMarker, from, StringComparison.Ordinal);
            bool isHold = hold >= 0 && (key < 0 || hold < key);
            marker = isHold ? HoldMarker : KeyMarker;
            return isHold ? hold : key;
        }

        private string ToHold(string key)
        {
            return _texts.Fill(_settings.Choice("interact_mode") == "tap" ? "keys.tap" : "keys.hold", "name", key);
        }

        private string NameFor(int slot, GameAction action)
        {
            if (slot < _hints.Length - 1)
            {
                return Of((DeviceKind)slot, action);
            }

            string keyboard = Of(DeviceKind.KeyboardMouse, action);
            string pad = Of(DeviceKind.Gamepad, action);
            return keyboard == pad ? pad : _texts.Fill("keys.either", "n", keyboard) + pad;
        }
    }
}
