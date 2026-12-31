using System.Collections.Generic;
using NeonFrost.Presentation.Input;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace NeonFrost.Host
{
    /// <summary>
    /// Ordnet jeder GameKey die Taste der angeschlossenen Tastatur zu. Buchstaben und Zeichen gelten nach der Beschriftung
    /// (deutsche Tastatur: Z und Y vertauscht), alles andere nach der Lage.
    /// </summary>
    internal sealed class KeyMap
    {
        private const int KeyCount = (int)GameKey.Period + 1;

        // In der Reihenfolge von GameKey.Space bis GameKey.PageDown.
        private static readonly IReadOnlyList<Key> Named = new[]
        {
            Key.Space, Key.Enter, Key.Escape, Key.Tab, Key.Backspace, Key.LeftShift, Key.RightShift, Key.LeftCtrl, Key.RightCtrl,
            Key.LeftAlt, Key.RightAlt, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Insert, Key.Delete, Key.Home,
            Key.End, Key.PageUp, Key.PageDown
        };

        private readonly KeyControl[] _keys = new KeyControl[KeyCount];
        private Keyboard _keyboard;
        private string _layout;

        public KeySet Read(Keyboard keyboard)
        {
            if (keyboard != _keyboard || keyboard.keyboardLayout != _layout)
            {
                _keyboard = keyboard;
                _layout = keyboard.keyboardLayout;
                Rebuild(keyboard);
            }

            var held = new KeySet();
            for (int i = 1; i < KeyCount; i++)
            {
                // Auch ein Druck, der im selben Bild wieder endete, zählt.
                held.Set((GameKey)i, _keys[i].isPressed || _keys[i].wasPressedThisFrame);
            }

            return held;
        }

        private void Rebuild(Keyboard keyboard)
        {
            for (int i = 0; i < 26; i++)
            {
                SetLabelled(keyboard, GameKey.A + i, ((char)('a' + i)).ToString(), Key.A + i);
            }

            for (int i = 0; i < 10; i++)
            {
                // Unitys Reihe beginnt mit der 1 und endet mit der 0.
                _keys[(int)GameKey.Digit0 + i] = keyboard[i == 0 ? Key.Digit0 : Key.Digit1 + (i - 1)];
                _keys[(int)GameKey.Numpad0 + i] = keyboard[Key.Numpad0 + i];
            }

            for (int i = 0; i < Named.Count; i++)
            {
                _keys[(int)GameKey.Space + i] = keyboard[Named[i]];
            }

            for (int i = 0; i < 12; i++)
            {
                _keys[(int)GameKey.F1 + i] = keyboard[Key.F1 + i];
            }

            _keys[(int)GameKey.NumpadEnter] = keyboard[Key.NumpadEnter];
            _keys[(int)GameKey.NumpadPlus] = keyboard[Key.NumpadPlus];
            _keys[(int)GameKey.NumpadMinus] = keyboard[Key.NumpadMinus];
            SetLabelled(keyboard, GameKey.Plus, "+", Key.Equals);
            SetLabelled(keyboard, GameKey.Minus, "-", Key.Minus);
            SetLabelled(keyboard, GameKey.Comma, ",", Key.Comma);
            SetLabelled(keyboard, GameKey.Period, ".", Key.Period);
        }

        private void SetLabelled(Keyboard keyboard, GameKey key, string label, Key fallback)
        {
            _keys[(int)key] = keyboard.FindKeyOnCurrentKeyboardLayout(label) ?? keyboard[fallback];
        }
    }
}
