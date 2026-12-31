using System;

namespace NeonFrost.Presentation.Input
{
    /// <summary>
    /// Benennt Tastaturtasten nach ihrer Beschriftung auf der angeschlossenen Tastatur (Z ist die Taste, auf der Z steht).
    /// Neue Tasten nur hinten anfügen, höchstens 128.
    /// </summary>
    public enum GameKey
    {
        None = 0,
        A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9,
        Space, Enter, Escape, Tab, Backspace,
        LeftShift, RightShift, LeftCtrl, RightCtrl, LeftAlt, RightAlt,
        Up, Down, Left, Right,
        Insert, Delete, Home, End, PageUp, PageDown,
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        Numpad0, Numpad1, Numpad2, Numpad3, Numpad4, Numpad5, Numpad6, Numpad7, Numpad8, Numpad9,
        NumpadEnter, NumpadPlus, NumpadMinus,
        Plus, Minus, Comma, Period
    }

    /// <summary>Nennt die Maustasten als Bitfeld.</summary>
    [Flags]
    public enum MouseButtons
    {
        None = 0,
        Left = 1,
        Right = 2,
        Middle = 4
    }

    /// <summary>Nennt die Gamepad-Tasten (Xbox-Beschriftung) als Bitfeld; Trigger gelten ab der Schwelle als Taste.</summary>
    [Flags]
    public enum PadButtons
    {
        None = 0,
        A = 1,
        B = 2,
        X = 4,
        Y = 8,
        LeftShoulder = 16,
        RightShoulder = 32,
        Back = 64,
        Start = 128,
        LeftStick = 256,
        RightStick = 512,
        DpadUp = 1024,
        DpadDown = 2048,
        DpadLeft = 4096,
        DpadRight = 8192,
        LeftTrigger = 16384,
        RightTrigger = 32768
    }

    /// <summary>Merkt sich je Taste ein Bit: gehalten oder nicht.</summary>
    public struct KeySet
    {
        private const int BitsPerWord = 64;

        private ulong _low;
        private ulong _high;

        public bool IsEmpty => _low == 0UL && _high == 0UL;

        public bool Has(GameKey key)
        {
            int index = (int)key;
            return index < BitsPerWord ? (_low & (1UL << index)) != 0UL : (_high & (1UL << (index - BitsPerWord))) != 0UL;
        }

        /// <summary>Setzt oder löscht eine Taste; None bleibt immer gelöscht.</summary>
        public void Set(GameKey key, bool held)
        {
            if (key == GameKey.None)
            {
                return;
            }

            int index = (int)key;
            if (index < BitsPerWord)
            {
                ulong bit = 1UL << index;
                _low = held ? _low | bit : _low & ~bit;
            }
            else
            {
                ulong bit = 1UL << (index - BitsPerWord);
                _high = held ? _high | bit : _high & ~bit;
            }
        }

        /// <summary>Tasten, die in beiden Sätzen gehalten sind.</summary>
        public KeySet And(KeySet other)
        {
            return new KeySet { _low = _low & other._low, _high = _high & other._high };
        }

        /// <summary>Tasten dieses Satzes, die in other nicht gehalten sind.</summary>
        public KeySet Without(KeySet other)
        {
            return new KeySet { _low = _low & ~other._low, _high = _high & ~other._high };
        }
    }
}
