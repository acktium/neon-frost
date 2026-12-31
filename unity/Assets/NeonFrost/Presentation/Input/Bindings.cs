using System;
using System.Collections.Generic;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Nennt alle Aktionen, denen eine Taste zugeordnet ist.</summary>
    public enum GameAction
    {
        MoveUp,
        MoveDown,
        MoveLeft,
        MoveRight,
        Fire,
        Melee,
        Dodge,
        Interact,
        Ability,
        SwitchGun,
        UseItem,
        NextItem,
        PrevItem,
        Sneak,
        Distract,
        Reload,
        NextHack,
        Pause
    }

    /// <summary>Unterscheidet die beiden Belegungen.</summary>
    public enum DeviceKind
    {
        KeyboardMouse,
        Gamepad
    }

    /// <summary>Sagt, was aus einem Wunsch zum Umbelegen wurde.</summary>
    public enum RebindOutcome
    {
        Done,

        /// <summary>Die Taste gehörte einer anderen Aktion; beide haben getauscht.</summary>
        Swapped,

        /// <summary>Taste ist fest vergeben (Menü, Zoom, feste Zweittaste); nichts geändert.</summary>
        Reserved,

        /// <summary>Taste gehört zur anderen Geräteart, oder die Aktion liegt dort fest auf dem Stick; nichts geändert.</summary>
        NotPossible
    }

    /// <summary>
    /// Ordnet Aktionen Tasten zu: je Aktion eine umbelegbare Haupttaste und höchstens eine feste Zweittaste,
    /// damit sich niemand aussperren kann.
    /// </summary>
    public sealed class Bindings
    {
        public const int ActionCount = (int)GameAction.Pause + 1;

        private readonly InputSource[] _keyboard = new InputSource[ActionCount];
        private readonly InputSource[] _pad = new InputSource[ActionCount];

        public Bindings()
        {
            Reset();
        }

        /// <summary>Stellt die Vorgabe wieder her.</summary>
        public void Reset()
        {
            Reset(DeviceKind.KeyboardMouse);
            Reset(DeviceKind.Gamepad);
        }

        public void Reset(DeviceKind device)
        {
            InputSource[] table = Table(device);
            for (int i = 0; i < ActionCount; i++)
            {
                table[i] = DefaultBindings.Primary(device, (GameAction)i);
            }
        }

        /// <summary>Die umbelegbare Taste; None, wenn die Aktion auf diesem Gerät keine hat (Laufen am Gamepad).</summary>
        public InputSource Primary(DeviceKind device, GameAction action)
        {
            return Table(device)[(int)action];
        }

        /// <summary>Die feste Zweittaste oder None.</summary>
        public InputSource Fixed(DeviceKind device, GameAction action)
        {
            return DefaultBindings.Fixed(device, action);
        }

        public RebindOutcome Rebind(DeviceKind device, GameAction action, InputSource source)
        {
            if (!DefaultBindings.CanBind(device, action, source))
            {
                return RebindOutcome.NotPossible;
            }

            InputSource[] table = Table(device);
            InputSource old = table[(int)action];
            if (old == source)
            {
                return RebindOutcome.Done;
            }

            if (DefaultBindings.IsReserved(device, action, source))
            {
                return RebindOutcome.Reserved;
            }

            int owner = Array.IndexOf(table, source);
            if (owner < 0)
            {
                table[(int)action] = source;
                return RebindOutcome.Done;
            }

            // Der Tausch darf der anderen Aktion keine Taste geben, die sie allein nie bekäme (etwa Esc von Pause).
            if (old.Kind == SourceKind.None || DefaultBindings.IsReserved(device, (GameAction)owner, old))
            {
                return RebindOutcome.Reserved;
            }

            table[(int)action] = source;
            table[owner] = old;
            return RebindOutcome.Swapped;
        }

        /// <summary>Schreibt beide Belegungen als Paare wie "KeyboardMouse.Interact" = "key:E".</summary>
        public void Write(ICollection<KeyValuePair<string, string>> target)
        {
            WriteDevice(DeviceKind.KeyboardMouse, target);
            WriteDevice(DeviceKind.Gamepad, target);
        }

        /// <summary>
        /// Liest Paare aus Write. Fehlende Aktionen behalten die Vorgabe. Ist eine Angabe unbrauchbar oder eine Taste
        /// doppelt vergeben, gilt für das ganze Gerät die Vorgabe und problems nennt den Grund.
        /// </summary>
        public void Read(IEnumerable<KeyValuePair<string, string>> data, ICollection<string> problems)
        {
            Reset();
            bool keyboardOk = true;
            bool padOk = true;
            bool knowsKeyboard = false;
            bool knowsPad = false;
            foreach (KeyValuePair<string, string> pair in data)
            {
                if (!TryParseName(pair.Key, out DeviceKind device, out GameAction action))
                {
                    problems.Add("Tastenbelegung: '" + pair.Key + "' ist unbekannt und wird übergangen.");
                }
                else if (!TryPlace(device, action, pair.Value))
                {
                    problems.Add("Tastenbelegung: '" + pair.Value + "' geht nicht für " + pair.Key + "; es gilt die Vorgabe.");
                    keyboardOk &= device != DeviceKind.KeyboardMouse;
                    padOk &= device != DeviceKind.Gamepad;
                }

                bool isNamed = action == GameAction.NextHack;
                knowsKeyboard |= isNamed && device == DeviceKind.KeyboardMouse;
                knowsPad |= isNamed && device == DeviceKind.Gamepad;
            }

            if (!knowsKeyboard)
            {
                YieldNextHack(_keyboard);
            }

            if (!knowsPad)
            {
                YieldNextHack(_pad);
            }

            ResetIfBroken(DeviceKind.KeyboardMouse, keyboardOk, problems);
            ResetIfBroken(DeviceKind.Gamepad, padOk, problems);
        }

        /// <summary>
        /// Einstellungen von früher kennen das Hackwechseln nicht. Liegt auf seiner Vorgabe schon etwas anderes, bleibt es
        /// unbelegt, statt die ganze Belegung der Brüder zu verwerfen.
        /// </summary>
        private static void YieldNextHack(InputSource[] table)
        {
            const int hack = (int)GameAction.NextHack;
            for (int i = 0; i < ActionCount; i++)
            {
                if (i != hack && table[i] == table[hack])
                {
                    table[hack] = InputSource.None;
                    return;
                }
            }
        }

        private bool TryPlace(DeviceKind device, GameAction action, string text)
        {
            if (!InputSource.TryParse(text, out InputSource source) || !DefaultBindings.CanBind(device, action, source))
            {
                return false;
            }

            if (source != DefaultBindings.Primary(device, action) && DefaultBindings.IsReserved(device, action, source))
            {
                return false;
            }

            Table(device)[(int)action] = source;
            return true;
        }

        private void ResetIfBroken(DeviceKind device, bool readable, ICollection<string> problems)
        {
            InputSource[] table = Table(device);
            for (int i = 0; readable && i < ActionCount; i++)
            {
                if (table[i].Kind != SourceKind.None && Array.IndexOf(table, table[i]) != i)
                {
                    problems.Add("Tastenbelegung: '" + table[i] + "' ist doppelt vergeben; es gilt die Vorgabe.");
                    readable = false;
                }
            }

            if (!readable)
            {
                Reset(device);
            }
        }

        private void WriteDevice(DeviceKind device, ICollection<KeyValuePair<string, string>> target)
        {
            InputSource[] table = Table(device);
            for (int i = 0; i < ActionCount; i++)
            {
                if (table[i].Kind != SourceKind.None)
                {
                    target.Add(new KeyValuePair<string, string>(device + "." + (GameAction)i, table[i].ToString()));
                }
            }
        }

        private static bool TryParseName(string name, out DeviceKind device, out GameAction action)
        {
            for (int d = 0; d <= (int)DeviceKind.Gamepad; d++)
            {
                for (int a = 0; a < ActionCount; a++)
                {
                    if (string.Equals(name, (DeviceKind)d + "." + (GameAction)a, StringComparison.Ordinal))
                    {
                        device = (DeviceKind)d;
                        action = (GameAction)a;
                        return true;
                    }
                }
            }

            device = default;
            action = default;
            return false;
        }

        private InputSource[] Table(DeviceKind device)
        {
            return device == DeviceKind.Gamepad ? _pad : _keyboard;
        }
    }
}
