using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Hält die Wahl der Brüder zu jeder Option aus Content/options und die Tastenbelegung. Eine neue Option braucht hier
    /// kein Feld: Wer sie auswertet, fragt mit Choice oder Value nach ihrer Kennung.
    /// </summary>
    public sealed class AppSettings
    {
        private const string OptionPrefix = "option.";
        private const string KeyPrefix = "taste.";
        private const string SizeOption = "resolution";
        private const string DisplayOption = "display";
        private const string WindowChoice = "window";
        private const string HolidayOption = "holiday";
        private const string FullscreenChoice = "fullscreen";

        private readonly ContentDb _content;
        private readonly Dictionary<string, string> _choices = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _hiddenSizes = new HashSet<string>(StringComparer.Ordinal);

        public AppSettings(ContentDb content)
        {
            _content = content;
        }

        public Bindings Bindings { get; } = new Bindings();

        /// <summary>Wächst mit jeder Änderung; wer etwas ableitet, vergleicht diese Zahl.</summary>
        public int Version { get; private set; }

        /// <summary>Gewählte Stufe einer Option; ohne Wahl ihre Vorgabe.</summary>
        public string Choice(string option)
        {
            return _choices.TryGetValue(option, out string choice) && IsOffered(option, choice)
                ? choice
                : _content.Options[option].DefaultChoice;
        }

        /// <summary>Siege über alle Läufe; jeder schaltet eine Stufe des Heiligabend-Modus frei, der erste die Goldspur.</summary>
        public int Wins { get; private set; }

        /// <summary>Stufe des Heiligabend-Modus für den nächsten neuen Lauf.</summary>
        public int HolidayLevel => (int)Value(HolidayOption);

        /// <summary>Winter auf jeder Ebene des nächsten neuen Laufs statt der Reise durchs Jahr.</summary>
        public bool IsAlwaysWinter => Choice("seasons") == "winter";

        /// <summary>Falsch für Stufen, die dieser Rechner nicht kann oder die noch kein Sieg freischaltet.</summary>
        public bool IsOffered(string option, string choice)
        {
            if (option == HolidayOption)
            {
                return Find(_content.Options[option], choice).Value <= Wins;
            }

            return option != SizeOption || !_hiddenSizes.Contains(choice);
        }

        /// <summary>Der Host nennt den Monitor; Auflösungen, die nicht darauf passen, fallen weg.</summary>
        public void FitMonitor(int width, int height)
        {
            _hiddenSizes.Clear();
            foreach (OptionChoiceDef choice in _content.Options[SizeOption].Choices)
            {
                if (TryParseSize(choice.Id, out int wide, out int high) && (wide > width || high > height))
                {
                    _hiddenSizes.Add(choice.Id);
                }
            }
        }

        /// <summary>Gewählte Auflösung; falsch heißt: die des Monitors.</summary>
        public bool TryGetSize(out int width, out int height)
        {
            return TryParseSize(Choice(SizeOption), out width, out height);
        }

        public bool IsWindow => Choice(DisplayOption) == WindowChoice;

        /// <summary>Wechselt zwischen Vollbild und Fenster; die Wahl wird gespeichert wie jede andere.</summary>
        public void ToggleWindow()
        {
            Set(DisplayOption, IsWindow ? FullscreenChoice : WindowChoice);
        }

        /// <summary>Zahl der gewählten Stufe (Faktor, Sekunden, Zoom), wie sie in der Option steht.</summary>
        public float Value(string option)
        {
            return Find(_content.Options[option], Choice(option)).Value;
        }

        public void Set(string option, string choice)
        {
            _choices[option] = Find(_content.Options[option], choice).Id;
            Version++;
        }

        /// <summary>Wählt die Stufe, deren Zahl value am nächsten liegt; ohne Änderung bleibt auch Version gleich.</summary>
        public void SetNearest(string option, float value)
        {
            IReadOnlyList<OptionChoiceDef> choices = _content.Options[option].Choices;
            OptionChoiceDef best = choices[0];
            foreach (OptionChoiceDef choice in choices)
            {
                best = Math.Abs(choice.Value - value) < Math.Abs(best.Value - value) ? choice : best;
            }

            if (best.Id != Choice(option))
            {
                Set(option, best.Id);
            }
        }

        /// <summary>AppFlow nennt die Siege aus dem Profil: beim Start und nach jedem Lauf.</summary>
        public void NoteWins(int wins)
        {
            Version += wins == Wins ? 0 : 1;
            Wins = wins;
        }

        // Bindings ändert sich ohne Set; so merken es alle, die Version vergleichen (Speichern, Tastennamen).
        /// <summary>Nach jeder Änderung an Bindings aufrufen.</summary>
        public void NoteBindingsChange()
        {
            Version++;
        }

        // "Alles auf Vorgabe" im Optionsmenü.
        /// <summary>Stellt alle Optionen und Tasten auf die Vorgabe.</summary>
        public void Reset()
        {
            _choices.Clear();
            Bindings.Reset();
            Version++;
        }

        /// <summary>Der Teil der Optionen, der Spielregeln berührt. GameApp gibt ihn mit RunCommand.SetOptions an den Lauf.</summary>
        public RunOptions ToRunOptions()
        {
            AssistLevelDef assist = _content.Tuning.Assist.Of(Choice("assist"));
            return new RunOptions(keepTogether: Choice("screen") == "never", aimAssistFactor: Value("aim_assist"),
                damageTakenFactor: assist.DamageTakenFactor, tapsToInteract: Choice("interact_mode") == "tap",
                hitStopFactor: Value("hit_stop"), reviveSecondsFactor: assist.ReviveSecondsFactor,
                reviveHealthFactor: assist.ReviveHealthFactor);
        }

        /// <summary>Überträgt die Bildoptionen auf den Splitscreen.</summary>
        public void Apply(SplitOptions split)
        {
            string screen = Choice("screen");
            split.Mode = screen == "split" ? SplitMode.Always : screen == "never" ? SplitMode.Never : SplitMode.Auto;
            split.Axis = Choice("split_axis") == "stacked" ? SplitAxis.Stacked : SplitAxis.SideBySide;
            split.LeftBrother = Choice("seat") == "small" ? 1 : 0;
            split.ZoomStepsOut = (int)Value("split_zoom");
            string blend = Choice("blend");
            split.Blend = blend == "fast" ? BlendSpeed.Fast : blend == "soft" ? BlendSpeed.Slow : BlendSpeed.Normal;
        }

        /// <summary>Schreibt alles als Zeilen "name=wert" für ISaveStore.</summary>
        public string Write()
        {
            var text = new StringBuilder();
            foreach (OptionDef option in _content.Options.All)
            {
                text.Append(OptionPrefix).Append(option.Id).Append('=').Append(Choice(option.Id)).Append('\n');
            }

            var keys = new List<KeyValuePair<string, string>>();
            Bindings.Write(keys);
            foreach (KeyValuePair<string, string> key in keys)
            {
                text.Append(KeyPrefix).Append(key.Key).Append('=').Append(key.Value).Append('\n');
            }

            return text.ToString();
        }

        /// <summary>
        /// Liest, was Write schrieb. Unbekanntes wird genannt und übergangen: Eine alte Datei darf den Start nie verhindern.
        /// </summary>
        public void Read(string text, ICollection<string> problems)
        {
            var keys = new List<KeyValuePair<string, string>>();
            foreach (string line in text.Split('\n'))
            {
                int split = line.IndexOf('=');
                if (split < 0)
                {
                    continue;
                }

                string name = line.Substring(0, split);
                string value = line.Substring(split + 1).Trim();
                if (name.StartsWith(KeyPrefix, StringComparison.Ordinal))
                {
                    keys.Add(new KeyValuePair<string, string>(name.Substring(KeyPrefix.Length), value));
                }
                else if (!TrySet(name, value))
                {
                    problems.Add("Unbekannte Einstellung: " + line.Trim());
                }
            }

            Bindings.Read(keys, problems);
            Version++;
        }

        // Kennungen wie "1920x1080"; "native" ist keine.
        private static bool TryParseSize(string choice, out int width, out int height)
        {
            int cross = choice.IndexOf('x');
            width = 0;
            height = 0;
            return cross > 0
                && int.TryParse(choice.Substring(0, cross), NumberStyles.None, CultureInfo.InvariantCulture, out width)
                && int.TryParse(choice.Substring(cross + 1), NumberStyles.None, CultureInfo.InvariantCulture, out height);
        }

        private static OptionChoiceDef Find(OptionDef option, string choice)
        {
            foreach (OptionChoiceDef candidate in option.Choices)
            {
                if (candidate.Id == choice)
                {
                    return candidate;
                }
            }

            throw new ArgumentException("Die Option " + option.Id + " hat keine Stufe " + choice + ".", nameof(choice));
        }

        private bool TrySet(string name, string choice)
        {
            string id = name.StartsWith(OptionPrefix, StringComparison.Ordinal) ? name.Substring(OptionPrefix.Length) : "";
            if (!_content.Options.Contains(id))
            {
                return false;
            }

            foreach (OptionChoiceDef candidate in _content.Options[id].Choices)
            {
                if (candidate.Id == choice)
                {
                    _choices[id] = choice;
                    return true;
                }
            }

            return false;
        }
    }
}
