using System;
using System.Globalization;
using System.Text;

namespace NeonFrost.Core.Content
{
    /// <summary>Trägt einen Schreibfehler samt Stelle vom Fundort bis zu Read.</summary>
    internal sealed class JsonSyntaxException : Exception
    {
        public JsonSyntaxException(int line, int column, string message, string remedy)
            : base(message)
        {
            Line = line;
            Column = column;
            Remedy = remedy;
        }

        public int Line { get; }
        public int Column { get; }
        public string Remedy { get; }
    }

    /// <summary>Wandert zeichenweise durch JSON-Text, zählt Zeile und Spalte und liest Texte und Zahlen.</summary>
    internal sealed class JsonCursor
    {
        private readonly string text;
        private int position;
        private int lineStart;

        public JsonCursor(string text)
        {
            this.text = text;
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                position = 1;
                lineStart = 1;
            }
        }

        public int Line { get; private set; } = 1;
        public int Column => position - lineStart + 1;
        public bool AtEnd => position >= text.Length;

        /// <summary>Das aktuelle Zeichen; am Ende der Datei das Nullzeichen.</summary>
        public char Current => AtEnd ? '\0' : text[position];

        public bool Is(char c)
        {
            return !AtEnd && text[position] == c;
        }

        public void Advance()
        {
            position++;
        }

        public string ReadLetters()
        {
            int start = position;
            while (!AtEnd && char.IsLetterOrDigit(text[position]))
            {
                position++;
            }

            return text.Substring(start, position - start);
        }

        public string ReadText()
        {
            int startColumn = Column;
            position++;
            var result = new StringBuilder();
            while (true)
            {
                if (AtEnd || text[position] == '\n' || text[position] == '\r')
                {
                    throw new JsonSyntaxException(Line, startColumn, "Der Text wird nicht mit \" geschlossen.",
                        "Setze ein \" an das Ende des Textes. Ein Zeilenumbruch im Text heißt \\n.");
                }

                char c = text[position];
                if (c == '"')
                {
                    position++;
                    return result.ToString();
                }

                if (c < ' ')
                {
                    throw Error("Im Text steht ein unsichtbares Steuerzeichen.", "Lösche es; ein Tabulator heißt \\t.");
                }

                position++;
                result.Append(c == '\\' ? ReadEscape() : c);
            }
        }

        private char ReadEscape()
        {
            char c = AtEnd ? ' ' : text[position];
            switch (c)
            {
                case '"':
                case '\\':
                case '/':
                    position++;
                    return c;
                case 'n':
                    position++;
                    return '\n';
                case 't':
                    position++;
                    return '\t';
                case 'r':
                    position++;
                    return '\r';
                case 'b':
                    position++;
                    return '\b';
                case 'f':
                    position++;
                    return '\f';
                case 'u':
                    return ReadUnicode();
                default:
                    throw Error("Nach dem Rückstrich steht " + Here() + ".", "Ein einzelner Rückstrich wird als \\\\ geschrieben.");
            }
        }

        private char ReadUnicode()
        {
            position++;
            if (position + 4 <= text.Length
                && ushort.TryParse(text.Substring(position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture,
                    out ushort code))
            {
                position += 4;
                return (char)code;
            }

            throw Error("Nach \\u müssen vier Hexadezimalziffern stehen.", "Schreibe das Zeichen direkt hinein, Umlaute sind erlaubt.");
        }

        public double ReadNumber()
        {
            int start = position;
            if (text[position] == '-')
            {
                position++;
            }

            int digits = position;
            SkipDigits("Nach dem Minuszeichen fehlt eine Ziffer.");
            if (text[digits] == '0' && position - digits > 1)
            {
                position = digits;
                throw Error("Eine Zahl darf nicht mit einer überflüssigen Null beginnen.", "Schreibe 5 statt 05.");
            }

            if (!AtEnd && text[position] == '.')
            {
                position++;
                SkipDigits("Nach dem Dezimalpunkt fehlt eine Ziffer.");
            }

            if (!AtEnd && (text[position] == 'e' || text[position] == 'E'))
            {
                position++;
                if (!AtEnd && (text[position] == '+' || text[position] == '-'))
                {
                    position++;
                }

                SkipDigits("Im Exponenten fehlt eine Ziffer.");
            }

            double value = double.Parse(text.Substring(start, position - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            if (double.IsInfinity(value))
            {
                throw Error("Die Zahl ist zu groß.", "Setze eine kleinere Zahl ein.");
            }

            return value;
        }

        private void SkipDigits(string messageIfNone)
        {
            int start = position;
            while (!AtEnd && IsDigit(text[position]))
            {
                position++;
            }

            if (position == start)
            {
                throw Error(messageIfNone, "Schreibe Zahlen mit Punkt, zum Beispiel 0.5.");
            }
        }

        public void SkipSpace()
        {
            while (!AtEnd)
            {
                char c = text[position];
                if (c == '\n')
                {
                    position++;
                    Line++;
                    lineStart = position;
                }
                else if (c == ' ' || c == '\t' || c == '\r')
                {
                    position++;
                }
                else if (c == '/' || c == '#')
                {
                    throw Error("Kommentare sind in JSON-Dateien nicht erlaubt.", "Lösche den Kommentar.");
                }
                else
                {
                    return;
                }
            }
        }

        public static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        public string Here()
        {
            return AtEnd ? "das Dateiende" : "'" + text[position] + "'";
        }

        public JsonSyntaxException Error(string message, string remedy)
        {
            return new JsonSyntaxException(Line, Column, message, remedy);
        }
    }
}
