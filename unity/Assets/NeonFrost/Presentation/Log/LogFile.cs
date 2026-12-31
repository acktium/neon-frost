using System.Globalization;
using System.Text;
using NeonFrost.Presentation.App;

namespace NeonFrost.Presentation.Log
{
    /// <summary>
    /// Legt das Protokoll über den Speicher des Hosts ab: je Programmstart ein Text, die ältesten werden überschrieben. Scheitert
    /// das Speichern, läuft das Spiel weiter; der Host meldet den Grund, und beim nächsten Mal wird es wieder versucht.
    /// </summary>
    internal sealed class LogFile
    {
        /// <summary>So viele Partien bleiben liegen; danach beginnt es wieder bei 1.</summary>
        public const int SlotCount = 20;

        private readonly ISaveStore _saves;
        private readonly StringBuilder _text = new StringBuilder(4096);
        private string _slot = "";
        private bool _isDirty;

        public LogFile(ISaveStore saves)
        {
            _saves = saves;
        }

        /// <summary>Wahr, wenn das letzte Speichern misslang.</summary>
        public bool HasFailed { get; private set; }

        public void Add(string line)
        {
            _text.Append(line).Append('\n');
            _isDirty = true;
        }

        /// <summary>Speichert, wenn es Neues gibt.</summary>
        public void Save()
        {
            if (!_isDirty)
            {
                return;
            }

            if (_slot.Length == 0)
            {
                _slot = TakeSlot();
            }

            HasFailed = !_saves.TrySave(_slot, _text.ToString());
            _isDirty = HasFailed;
        }

        private string TakeSlot()
        {
            int last = _saves.TryLoad(SaveNames.LogIndex, out string text)
                && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;
            int next = last >= 1 && last < SlotCount ? last + 1 : 1;
            string digits = next.ToString(CultureInfo.InvariantCulture);
            _saves.TrySave(SaveNames.LogIndex, digits);
            return SaveNames.LogPrefix + digits;
        }
    }
}
