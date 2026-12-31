using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeonFrost.Presentation.Log
{
    /// <summary>Baut eine Zeile des Protokolls: ein JSON-Objekt mit kurzen Namen. Zahlen haben höchstens eine Nachkommastelle.</summary>
    internal sealed class JsonLine
    {
        private readonly StringBuilder _text = new StringBuilder(256);
        private bool _needsComma;

        public JsonLine Open(string kind)
        {
            _text.Clear();
            _text.Append('{');
            _needsComma = false;
            return Text("art", kind);
        }

        public JsonLine Text(string name, string value)
        {
            Name(name);
            Quote(value);
            return this;
        }

        public JsonLine Number(string name, float value)
        {
            Name(name);
            Append(value);
            return this;
        }

        public JsonLine Flag(string name, bool value)
        {
            Name(name);
            _text.Append(value ? "true" : "false");
            return this;
        }

        public JsonLine Texts(string name, IReadOnlyList<string> values)
        {
            Name(name);
            _text.Append('[');
            for (int i = 0; i < values.Count; i++)
            {
                _text.Append(i > 0 ? "," : "");
                Quote(values[i]);
            }

            _text.Append(']');
            return this;
        }

        /// <summary>Zahlen je Kennung, in der Reihenfolge der Liste.</summary>
        public JsonLine Sums(string name, IReadOnlyList<KeyValuePair<string, float>> sums)
        {
            Name(name);
            _text.Append('{');
            _needsComma = false;
            for (int i = 0; i < sums.Count; i++)
            {
                Number(sums[i].Key, sums[i].Value);
            }

            _text.Append('}');
            _needsComma = true;
            return this;
        }

        public JsonLine OpenList(string name)
        {
            Name(name);
            _text.Append('[');
            _needsComma = false;
            return this;
        }

        public JsonLine OpenItem()
        {
            Comma();
            _text.Append('{');
            _needsComma = false;
            return this;
        }

        public JsonLine CloseItem()
        {
            _text.Append('}');
            _needsComma = true;
            return this;
        }

        public JsonLine CloseList()
        {
            _text.Append(']');
            _needsComma = true;
            return this;
        }

        /// <summary>Schließt das Objekt und gibt die ganze Zeile zurück, ohne Zeilenende.</summary>
        public string Close()
        {
            return _text.Append('}').ToString();
        }

        private void Name(string name)
        {
            Comma();
            Quote(name);
            _text.Append(':');
        }

        private void Comma()
        {
            _text.Append(_needsComma ? "," : "");
            _needsComma = true;
        }

        private void Append(float value)
        {
            bool isFinite = !float.IsNaN(value) && !float.IsInfinity(value);
            _text.Append(isFinite ? value.ToString("0.#", CultureInfo.InvariantCulture) : "0");
        }

        private void Quote(string value)
        {
            _text.Append('"');
            foreach (char c in value ?? "")
            {
                if (c == '"' || c == '\\')
                {
                    _text.Append('\\').Append(c);
                }
                else
                {
                    _text.Append(c < ' ' ? ' ' : c);
                }
            }

            _text.Append('"');
        }
    }
}
