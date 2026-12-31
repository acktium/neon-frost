using System.Collections.Generic;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Stelle und Länge einer Zeichenkette im Quelltext, samt Anführungszeichen und Vorzeichen ($, @).</summary>
    internal readonly struct TextSpan
    {
        public TextSpan(int start, int length)
        {
            Start = start;
            Length = length;
        }

        public int Start { get; }
        public int Length { get; }
    }

    /// <summary>
    /// Blendet in C#-Text Kommentare, Zeichenketten und Zeichen aus. Länge und Zeilen bleiben gleich, damit Fundstellen stimmen.
    /// Code in den geschweiften Klammern von $"..." bleibt sichtbar.
    /// </summary>
    internal sealed class SourceMask
    {
        private readonly string text;
        private readonly char[] result;
        private readonly List<TextSpan> strings = new List<TextSpan>();
        private int position;

        private SourceMask(string text)
        {
            this.text = text;
            result = text.ToCharArray();
        }

        public static string Hide(string text)
        {
            return new string(Read(text).result);
        }

        /// <summary>Alle Zeichenketten in der Reihenfolge ihres Endes; Kommentare zählen nicht.</summary>
        public static IReadOnlyList<TextSpan> Strings(string text)
        {
            return Read(text).strings;
        }

        private static SourceMask Read(string text)
        {
            var mask = new SourceMask(text);
            while (mask.position < text.Length)
            {
                mask.ReadCode(false);
            }

            return mask;
        }

        private char Peek(int offset = 0)
        {
            return position + offset < text.Length ? text[position + offset] : '\0';
        }

        private void Blank(int count = 1)
        {
            for (int i = 0; i < count && position < text.Length; i++, position++)
            {
                if (text[position] != '\n' && text[position] != '\r')
                {
                    result[position] = ' ';
                }
            }
        }

        // In einer Einfügung ({...} in $"...") endet der Code an der zugehörigen } oder am : der Formatangabe.
        private void ReadCode(bool inHole)
        {
            int depth = 0;
            while (position < text.Length)
            {
                char c = Peek();
                if (inHole && depth == 0 && (c == '}' || c == ':'))
                {
                    return;
                }

                if (c == '/' && Peek(1) == '/')
                {
                    BlankUntilLineEnd();
                }
                else if (c == '/' && Peek(1) == '*')
                {
                    BlankBlockComment();
                }
                else if (c == '\'')
                {
                    BlankCharacter();
                }
                else if (!TryReadString())
                {
                    if (c == '(' || c == '[' || c == '{')
                    {
                        depth++;
                    }
                    else if (c == ')' || c == ']' || c == '}')
                    {
                        depth--;
                    }

                    position++;
                }
            }
        }

        private bool TryReadString()
        {
            bool interpolated = false;
            bool verbatim = false;
            int length = 0;
            for (; length < 2; length++)
            {
                char c = Peek(length);
                if (c == '$')
                {
                    interpolated = true;
                }
                else if (c == '@')
                {
                    verbatim = true;
                }
                else
                {
                    break;
                }
            }

            if (Peek(length) != '"')
            {
                return false;
            }

            int start = position;
            Blank(length + 1);
            ReadStringBody(interpolated, verbatim);
            strings.Add(new TextSpan(start, position - start));
            return true;
        }

        private void ReadStringBody(bool interpolated, bool verbatim)
        {
            while (position < text.Length)
            {
                char c = Peek();
                char next = Peek(1);
                if (c == '"')
                {
                    if (verbatim && next == '"')
                    {
                        Blank(2);
                        continue;
                    }

                    Blank();
                    return;
                }

                if (!verbatim && c == '\n')
                {
                    return;
                }

                if (!verbatim && c == '\\')
                {
                    Blank(2);
                }
                else if (interpolated && c == '{' && next == '{')
                {
                    Blank(2);
                }
                else if (interpolated && c == '{')
                {
                    Blank();
                    ReadCode(true);
                    while (position < text.Length && Peek() != '}')
                    {
                        Blank();
                    }

                    Blank();
                }
                else
                {
                    Blank();
                }
            }
        }

        private void BlankUntilLineEnd()
        {
            while (position < text.Length && Peek() != '\n')
            {
                Blank();
            }
        }

        private void BlankBlockComment()
        {
            Blank(2);
            while (position < text.Length && !(Peek() == '*' && Peek(1) == '/'))
            {
                Blank();
            }

            Blank(2);
        }

        private void BlankCharacter()
        {
            Blank();
            while (position < text.Length && Peek() != '\'' && Peek() != '\n')
            {
                Blank(Peek() == '\\' ? 2 : 1);
            }

            if (Peek() == '\'')
            {
                Blank();
            }
        }
    }
}
