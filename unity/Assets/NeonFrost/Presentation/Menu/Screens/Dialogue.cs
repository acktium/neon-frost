using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeigt ein Gespräch Zeile für Zeile wie getippt. Bestätigen zeigt erst die ganze Zeile, dann die nächste; ohne Eingabe
    /// geht es nach kurzer Zeit weiter; Zurück überspringt alles.
    /// </summary>
    public sealed class Dialogue
    {
        private const float DefaultRowHeight = 40f;

        private readonly IReadOnlyList<string> _lines;
        private readonly string[] _typed;
        private readonly MenuTuning _tuning;
        private float _letters;
        private float _held;

        public Dialogue(IReadOnlyList<string> lines, MenuTuning tuning)
        {
            _tuning = tuning;
            _lines = lines;
            _typed = new string[lines.Count];
        }

        /// <summary>Nummer der laufenden Zeile.</summary>
        public int Index { get; private set; }

        /// <summary>So viele Buchstaben der laufenden Zeile sind getippt.</summary>
        public int Letters => IsDone ? 0 : (int)MathUtil.Clamp(_letters, 0f, _lines[Index].Length);

        public bool IsDone => Index >= _lines.Count;

        public void Update(in MenuInput input, float deltaSeconds)
        {
            if (IsDone)
            {
                return;
            }

            if (input.Has(MenuButtons.Back))
            {
                Index = _lines.Count;
                return;
            }

            bool isComplete = _letters >= _lines[Index].Length;
            _letters += _tuning.LettersPerSecond * deltaSeconds;
            _held = isComplete ? _held + deltaSeconds : 0f;
            if (input.Has(MenuButtons.Confirm) || input.PointerClicked)
            {
                if (!isComplete)
                {
                    _letters = _lines[Index].Length;
                    return;
                }

                Next();
            }
            else if (_held >= _tuning.LineHoldSeconds)
            {
                Next();
            }
        }

        /// <summary>Schreibt alle Zeilen bis zur laufenden untereinander, mittig in area.</summary>
        public void Paint(List<UiItem> ui, RectF area, float rowHeight = DefaultRowHeight)
        {
            for (int i = 0; i < _lines.Count && i <= Index; i++)
            {
                bool isCurrent = i == Index;
                string line = _lines[i];
                string shown = isCurrent ? Typed(i) : line;

                // Schriftgröße nach der ganzen Zeile, sonst schrumpft sie beim Tippen.
                float size = TextFit.SizeFor(line, area.Width, 22f);
                ui.Add(UiItem.Text(new RectF(area.X, area.Y + i * rowHeight, area.Width, rowHeight), shown, size,
                    isCurrent ? HudStyle.Text : HudStyle.Dim, UiAlign.Center));
            }
        }

        private void Next()
        {
            Index++;
            _letters = 0f;
            _held = 0f;
        }

        private string Typed(int index)
        {
            string line = _lines[index];
            int count = (int)MathUtil.Clamp(_letters, 0f, line.Length);
            if (_typed[index] == null || _typed[index].Length != count)
            {
                _typed[index] = line.Substring(0, count);
            }

            return _typed[index];
        }
    }
}
