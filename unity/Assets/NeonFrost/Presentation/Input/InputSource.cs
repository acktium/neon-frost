using System;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Nennt die Geräteart, zu der eine Eingabequelle gehört.</summary>
    public enum SourceKind
    {
        None,
        Key,
        Mouse,
        Pad
    }

    /// <summary>Benennt eine einzelne Taste auf Tastatur, Maus oder Gamepad, lesbar und schreibbar als Text wie "key:E".</summary>
    public readonly struct InputSource : IEquatable<InputSource>
    {
        private const string KeyPrefix = "key:";
        private const string MousePrefix = "mouse:";
        private const string PadPrefix = "pad:";

        public readonly SourceKind Kind;
        private readonly int _code;

        private InputSource(SourceKind kind, int code)
        {
            Kind = kind;
            _code = code;
        }

        public static InputSource None => default;

        public GameKey Key => Kind == SourceKind.Key ? (GameKey)_code : GameKey.None;
        public MouseButtons MouseButton => Kind == SourceKind.Mouse ? (MouseButtons)_code : MouseButtons.None;
        public PadButtons PadButton => Kind == SourceKind.Pad ? (PadButtons)_code : PadButtons.None;

        public static InputSource Of(GameKey key)
        {
            return key == GameKey.None ? None : new InputSource(SourceKind.Key, (int)key);
        }

        public static InputSource Of(MouseButtons button)
        {
            return button == MouseButtons.None ? None : new InputSource(SourceKind.Mouse, (int)button);
        }

        public static InputSource Of(PadButtons button)
        {
            return button == PadButtons.None ? None : new InputSource(SourceKind.Pad, (int)button);
        }

        public static bool TryParse(string text, out InputSource source)
        {
            source = None;
            if (text == null)
            {
                return false;
            }

            if (text.StartsWith(KeyPrefix, StringComparison.Ordinal) && TryName(text, KeyPrefix, out GameKey key))
            {
                source = Of(key);
            }
            else if (text.StartsWith(MousePrefix, StringComparison.Ordinal) && TryName(text, MousePrefix, out MouseButtons mouse))
            {
                source = Of(mouse);
            }
            else if (text.StartsWith(PadPrefix, StringComparison.Ordinal) && TryName(text, PadPrefix, out PadButtons pad))
            {
                source = Of(pad);
            }

            return source.Kind != SourceKind.None;
        }

        public static bool operator ==(InputSource a, InputSource b) => a.Equals(b);
        public static bool operator !=(InputSource a, InputSource b) => !a.Equals(b);

        public bool Equals(InputSource other)
        {
            return Kind == other.Kind && _code == other._code;
        }

        public override bool Equals(object obj)
        {
            return obj is InputSource other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine((int)Kind, _code);
        }

        public override string ToString()
        {
            switch (Kind)
            {
                case SourceKind.Key:
                    return KeyPrefix + Key;
                case SourceKind.Mouse:
                    return MousePrefix + MouseButton;
                case SourceKind.Pad:
                    return PadPrefix + PadButton;
                default:
                    return string.Empty;
            }
        }

        // Der Rückvergleich lehnt Zahlen ("12") und Kombinationen ("A, B") ab, die Enum.TryParse sonst annimmt.
        private static bool TryName<T>(string text, string prefix, out T value) where T : struct
        {
            string name = text.Substring(prefix.Length);
            return Enum.TryParse(name, false, out value) && Enum.IsDefined(typeof(T), value)
                && string.Equals(value.ToString(), name, StringComparison.Ordinal);
        }
    }
}
