using System;
using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Content;
using NeonFrost.Presentation.App;

namespace NeonFrost.Host
{
    /// <summary>
    /// Liest die Startparameter: -ebene n, -etage n, -raum karte, -seed s, -content ordner, -fenster, -vsync, -selbsttest,
    /// -bildtest ordner, -szene name.
    /// Was Unity selbst versteht (-batchmode ...), wird übergangen; ein falscher Wert ist ein Fehler und wird nie still ersetzt.
    /// </summary>
    internal sealed class HostArguments
    {
        private static readonly IReadOnlyList<string> WithValue = new[]
        {
            "-ebene", "-etage", "-raum", "-seed", "-content", "-bildtest", "-szene"
        };

        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<string> _problems = new List<string>();

        public HostArguments(IReadOnlyList<string> arguments)
        {
            // Das erste Wort ist das Programm selbst.
            for (int i = 1; i < arguments.Count; i++)
            {
                string name = arguments[i];
                bool needsValue = ((IList<string>)WithValue).Contains(name);
                if (needsValue && (i + 1 == arguments.Count || arguments[i + 1].StartsWith("-", StringComparison.Ordinal)))
                {
                    _problems.Add("Hinter " + name + " fehlt der Wert.");
                    continue;
                }

                _values[name] = needsValue ? arguments[++i] : "";
            }
        }

        /// <summary>Anderer Inhaltsordner (AUSPROBIEREN.bat); null: der übliche.</summary>
        public string ContentPath => Value("-content");

        public bool Windowed => _values.ContainsKey("-fenster");
        public bool UsesVSync => _values.ContainsKey("-vsync");

        /// <summary>Kurzer Lauf ohne Bild und Ton nach dem Bau; endet von selbst.</summary>
        public bool IsSelfTest => _values.ContainsKey("-selbsttest");

        /// <summary>Ordner für die Bilder des Bildtests; null: kein Bildtest.</summary>
        public string PictureFolder => Value("-bildtest");

        /// <summary>Einzige Szene des Bildtests; null: alle.</summary>
        public string PictureScene => Value("-szene");

        /// <summary>Wahr: Niemand sitzt davor; kein Ton, und ein Fehler beendet das Programm.</summary>
        public bool IsUnattended => IsSelfTest || PictureFolder != null;

        /// <summary>Wahr: gezielter Start zum Ausprobieren; er darf den gespeicherten Lauf der Brüder nicht überschreiben.</summary>
        public bool IsTrial => IsSelfTest || Value("-ebene") != null || Value("-etage") != null || Value("-raum") != null;

        /// <summary>Überträgt die Werte. Die Liste ist leer, wenn alles stimmt.</summary>
        public IReadOnlyList<string> Apply(StartOptions start, ContentDb content)
        {
            start.SkipsMenus |= IsTrial;
            int floors = content.Floors.Count;
            start.StartFloor = (int)Number("-ebene", 1, (ulong)floors, "eine Zahl von 1 bis " + floors, (ulong)start.StartFloor);
            int stages = content.Floors.All[start.StartFloor - 1].LastStage;
            start.StartStage = (int)Number("-etage", 1, (ulong)stages, "eine Etage dieser Ebene, 1 bis " + stages, (ulong)start.StartStage);
            start.Seed = Number("-seed", 0, ulong.MaxValue, "eine ganze Zahl ab 0", start.Seed);
            string room = Value("-raum");
            if (room != null && !content.Levels.Contains(room))
            {
                _problems.Add("Die Karte \"" + room + "\" gibt es nicht (Dateinamen in Content/levels, zum Beispiel e03_v02).");
            }

            start.Level = room ?? start.Level;
            return _problems;
        }

        private string Value(string name) => _values.TryGetValue(name, out string value) ? value : null;

        private ulong Number(string name, ulong min, ulong max, string allowed, ulong preset)
        {
            string text = Value(name);
            if (text == null)
            {
                return preset;
            }

            if (ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong number) && number >= min && number <= max)
            {
                return number;
            }

            _problems.Add(name + " braucht " + allowed + ", nicht \"" + text + "\".");
            return preset;
        }
    }
}
