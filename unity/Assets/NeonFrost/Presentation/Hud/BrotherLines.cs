using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Merkt sich je Bruder die eine kurze Zeile über seinem Kasten; eine neue ersetzt die alte sofort.</summary>
    public sealed class BrotherLines
    {
        private readonly TuningSet _tuning;
        private readonly string[] _texts = new string[DeviceSeats.BrotherCount];
        private readonly bool[] _isRefusal = new bool[DeviceSeats.BrotherCount];
        private readonly float[] _left = new float[DeviceSeats.BrotherCount];

        public BrotherLines(TuningSet tuning)
        {
            _tuning = tuning;
        }

        /// <summary>Zeile eines Bruders; null, wenn gerade keine zu sehen ist.</summary>
        public string TextOf(int brother)
        {
            return _left[brother] > 0f ? _texts[brother] : null;
        }

        /// <summary>Wahr, wenn die Zeile sagt, warum etwas nicht ging.</summary>
        public bool IsRefusal(int brother)
        {
            return _isRefusal[brother];
        }

        public void Set(int brother, string text, bool isRefusal)
        {
            _texts[brother] = text;
            _isRefusal[brother] = isRefusal;
            _left[brother] = MathF.Max(_tuning.Hud.LineSeconds, text.Length * _tuning.Feedback.SecondsPerLetter);
        }

        public void Update(float deltaSeconds)
        {
            for (int i = 0; i < _left.Length; i++)
            {
                _left[i] -= deltaSeconds;
            }
        }

        public void Clear()
        {
            Array.Clear(_left, 0, _left.Length);
        }
    }
}
