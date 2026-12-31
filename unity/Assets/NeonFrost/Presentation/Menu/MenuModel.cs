using System;
using System.Collections.Generic;

namespace NeonFrost.Presentation.Menu
{
    /// <summary>Nennt die Arten von Menüzeilen.</summary>
    public enum MenuEntryKind
    {
        Action,
        Submenu,
        Toggle,
        Choice,
        Slider
    }

    /// <summary>
    /// Beschreibt eine Menüzeile samt ihrem Wert. Was der Wert bewirkt, entscheidet der Bildschirm, der ihn liest.
    /// </summary>
    public sealed class MenuEntry
    {
        private static readonly IReadOnlyList<string> OffOn = new[] { "Aus", "An" };

        private readonly IReadOnlyList<string> _choices;
        private readonly string _unit;
        private int _value;

        private MenuEntry(MenuEntryKind kind, string id, string label, int min, int max, int step, int value, string unit,
            IReadOnlyList<string> choices)
        {
            if (step <= 0 || max < min || value < min || value > max)
            {
                throw new ArgumentException("Menüzeile '" + id + "': Der Wert " + value + " passt nicht zu " + min + " bis " + max
                    + " in Schritten von " + step + ".");
            }

            Kind = kind;
            Id = id;
            Label = label;
            Min = min;
            Max = max;
            Step = step;
            _unit = unit;
            _choices = choices;
            _value = value;
            ValueText = Describe(value);
        }

        public MenuEntryKind Kind { get; }

        /// <summary>Kennung, an der der Bildschirm die Zeile erkennt.</summary>
        public string Id { get; }

        public string Label { get; }

        /// <summary>Erklärsatz zur Zeile; den Ort bestimmt der Bildschirm.</summary>
        public string Help { get; set; } = string.Empty;

        /// <summary>Falsch: Zeile ist grau und wird beim Blättern übersprungen.</summary>
        public bool Enabled { get; set; } = true;

        public int Min { get; }
        public int Max { get; }
        public int Step { get; }

        /// <summary>Umschalter 0 oder 1, Stufenwahl Index der Stufe, Schieber der Wert selbst.</summary>
        public int Value
        {
            get => _value;
            set
            {
                if (value < Min || value > Max)
                {
                    throw new ArgumentOutOfRangeException(nameof(value),
                        "Menüzeile '" + Id + "': " + value + " liegt nicht zwischen " + Min + " und " + Max + ".");
                }

                if (value != _value)
                {
                    _value = value;
                    ValueText = Describe(value);
                }
            }
        }

        /// <summary>Angezeigter Wert; leer bei Aktion und Untermenü.</summary>
        public string ValueText { get; private set; }

        public bool HasValue => Kind != MenuEntryKind.Action && Kind != MenuEntryKind.Submenu;

        /// <summary>Lage des Werts zwischen Min und Max, 0..1.</summary>
        public float Fraction => Max > Min ? (_value - Min) / (float)(Max - Min) : 0f;

        public static MenuEntry Action(string id, string label)
        {
            return new MenuEntry(MenuEntryKind.Action, id, label, 0, 0, 1, 0, string.Empty, null);
        }

        public static MenuEntry Submenu(string id, string label)
        {
            return new MenuEntry(MenuEntryKind.Submenu, id, label, 0, 0, 1, 0, string.Empty, null);
        }

        public static MenuEntry Toggle(string id, string label, bool on)
        {
            return new MenuEntry(MenuEntryKind.Toggle, id, label, 0, 1, 1, on ? 1 : 0, string.Empty, OffOn);
        }

        public static MenuEntry Choice(string id, string label, IReadOnlyList<string> choices, int value)
        {
            return new MenuEntry(MenuEntryKind.Choice, id, label, 0, choices.Count - 1, 1, value, string.Empty, choices);
        }

        /// <summary>Schieber über ganze Zahlen; unit wird an die Zahl gehängt, etwa " %".</summary>
        public static MenuEntry Slider(string id, string label, int min, int max, int step, int value, string unit)
        {
            return new MenuEntry(MenuEntryKind.Slider, id, label, min, max, step, value, unit, null);
        }

        /// <summary>
        /// Ändert den Wert um Schritte und meldet, ob sich etwas geändert hat.
        /// Umschalter und Stufenwahl laufen um, Schieber halten am Anschlag.
        /// </summary>
        internal bool Move(int steps)
        {
            if (!HasValue)
            {
                return false;
            }

            int before = _value;
            if (Kind == MenuEntryKind.Slider)
            {
                Value = Math.Max(Min, Math.Min(Max, _value + steps * Step));
            }
            else
            {
                int count = Max - Min + 1;
                Value = Min + (((_value - Min + steps) % count) + count) % count;
            }

            return _value != before;
        }

        /// <summary>Setzt einen Schieber auf die Stufe, die dem Anteil 0..1 am nächsten liegt.</summary>
        internal bool MoveToFraction(float fraction)
        {
            int before = _value;
            int steps = (int)MathF.Round(fraction * (Max - Min) / Step);
            Value = Math.Max(Min, Math.Min(Max, Min + steps * Step));
            return _value != before;
        }

        private string Describe(int value)
        {
            if (!HasValue)
            {
                return string.Empty;
            }

            return _choices != null ? _choices[value] : value + _unit;
        }
    }

    /// <summary>Nennt, was in einem Bild im Menü geschah; daran hängen auch die Klänge.</summary>
    public enum MenuEventKind
    {
        None,

        /// <summary>Andere Zeile gewählt.</summary>
        Moved,

        /// <summary>Wert der Zeile geändert.</summary>
        Changed,

        /// <summary>Aktion oder Untermenü bestätigt.</summary>
        Activated,

        Back,

        /// <summary>Gesperrte Zeile angeklickt.</summary>
        Denied
    }

    /// <summary>Meldet höchstens ein Ereignis je Bild samt der betroffenen Zeile.</summary>
    public readonly struct MenuEvent
    {
        public readonly MenuEventKind Kind;

        /// <summary>Betroffene Zeile; null bei None und Back.</summary>
        public readonly MenuEntry Entry;

        public MenuEvent(MenuEventKind kind, MenuEntry entry)
        {
            Kind = kind;
            Entry = entry;
        }
    }
}
