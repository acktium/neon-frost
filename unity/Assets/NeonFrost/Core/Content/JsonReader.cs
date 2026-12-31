using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Zerlegt JSON-Text streng (keine Kommentare, keine überzähligen Kommas) und meldet Fehler auf Deutsch.</summary>
    public sealed class JsonReader
    {
        private const int MaxDepth = 64;

        private readonly string file;
        private readonly JsonCursor cursor;
        private readonly ProblemList problems;
        private int depth;

        private JsonReader(string file, string text, ProblemList problems)
        {
            this.file = file;
            cursor = new JsonCursor(text);
            this.problems = problems;
        }

        /// <summary>
        /// Liest eine ganze Datei. Bei einem Schreibfehler steht genau ein Problem (D1) in problems und das Ergebnis ist null;
        /// doppelte Felder werden zusätzlich gesammelt (D10).
        /// </summary>
        public static JsonValue Read(string file, string text, ProblemList problems)
        {
            var reader = new JsonReader(file, text, problems);
            try
            {
                return reader.ReadDocument();
            }
            catch (JsonSyntaxException error)
            {
                problems.Add(ProblemFactory.BadJson(file, error.Line, error.Column, error.Message, error.Remedy));
                return null;
            }
        }

        private JsonValue ReadDocument()
        {
            cursor.SkipSpace();
            if (cursor.AtEnd)
            {
                throw cursor.Error("Die Datei ist leer.", "Schreibe mindestens { } hinein oder lösche die Datei.");
            }

            JsonValue root = ReadValue();
            cursor.SkipSpace();
            if (!cursor.AtEnd)
            {
                throw cursor.Error("Nach dem Ende steht noch " + cursor.Here() + ".",
                    "Lösche alles hinter der letzten schließenden Klammer.");
            }

            return root;
        }

        private JsonValue ReadValue()
        {
            int startLine = cursor.Line;
            int startColumn = cursor.Column;
            if (cursor.AtEnd)
            {
                throw cursor.Error("Hier fehlt ein Wert; die Datei endet zu früh.", "Ergänze den Wert und die fehlenden Klammern.");
            }

            char c = cursor.Current;
            if (c == '{')
            {
                return ReadObject(startLine, startColumn);
            }

            if (c == '[')
            {
                return ReadList(startLine, startColumn);
            }

            if (c == '"')
            {
                return JsonValue.OfText(startLine, startColumn, cursor.ReadText());
            }

            if (c == '-' || JsonCursor.IsDigit(c))
            {
                return JsonValue.OfNumber(startLine, startColumn, cursor.ReadNumber());
            }

            if (char.IsLetter(c))
            {
                return ReadWord(startLine, startColumn);
            }

            throw cursor.Error("Hier wird ein Wert erwartet, da steht aber " + cursor.Here() + ".",
                "Schreibe eine Zahl, einen Text in \"...\", true, false, eine Liste [ ] oder ein Objekt { }.");
        }

        private JsonValue ReadObject(int startLine, int startColumn)
        {
            Enter();
            var members = new List<JsonMember>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            while (true)
            {
                cursor.SkipSpace();
                if (cursor.Is('}') && members.Count == 0)
                {
                    break;
                }

                if (!cursor.Is('"'))
                {
                    throw cursor.Error("Hier wird ein Feldname in Anführungszeichen erwartet, da steht aber " + cursor.Here() + ".",
                        "Schreibe \"feldname\": wert. Nach dem letzten Feld steht kein Komma.");
                }

                int nameLine = cursor.Line;
                int nameColumn = cursor.Column;
                string name = cursor.ReadText();
                cursor.SkipSpace();
                if (!cursor.Is(':'))
                {
                    throw cursor.Error("Nach dem Feldnamen \"" + name + "\" fehlt der Doppelpunkt.", "Schreibe \"" + name + "\": wert.");
                }

                cursor.Advance();
                cursor.SkipSpace();
                JsonValue value = ReadValue();
                if (names.Add(name))
                {
                    members.Add(new JsonMember(name, nameLine, nameColumn, value));
                }
                else
                {
                    problems.Add(ProblemFactory.DuplicateField(file, nameLine, name));
                }

                if (!ReadSeparator('}'))
                {
                    break;
                }
            }

            Leave();
            return JsonValue.OfObject(startLine, startColumn, members);
        }

        private JsonValue ReadList(int startLine, int startColumn)
        {
            Enter();
            var items = new List<JsonValue>();
            while (true)
            {
                cursor.SkipSpace();
                if (cursor.Is(']'))
                {
                    if (items.Count == 0)
                    {
                        break;
                    }

                    throw cursor.Error("Vor der schließenden Klammer steht ein Komma zu viel.",
                        "Lösche das Komma nach dem letzten Eintrag.");
                }

                items.Add(ReadValue());
                if (!ReadSeparator(']'))
                {
                    break;
                }
            }

            Leave();
            return JsonValue.OfList(startLine, startColumn, items);
        }

        // Wahr nach einem Komma, falsch vor der schließenden Klammer.
        private bool ReadSeparator(char close)
        {
            cursor.SkipSpace();
            if (cursor.Is(','))
            {
                cursor.Advance();
                return true;
            }

            if (cursor.Is(close))
            {
                return false;
            }

            throw cursor.Error("Hier fehlt ein Komma oder die schließende Klammer " + close + ", da steht aber " + cursor.Here() + ".",
                "Trenne Einträge mit einem Komma und schließe am Ende mit " + close + ".");
        }

        private void Enter()
        {
            cursor.Advance();
            depth++;
            if (depth > MaxDepth)
            {
                throw cursor.Error("Zu tief verschachtelt (mehr als " + MaxDepth + " Klammern).", "Baue den Inhalt flacher auf.");
            }
        }

        private void Leave()
        {
            cursor.Advance();
            depth--;
        }

        private JsonValue ReadWord(int startLine, int startColumn)
        {
            string word = cursor.ReadLetters();
            switch (word)
            {
                case "true":
                    return JsonValue.OfBool(startLine, startColumn, true);
                case "false":
                    return JsonValue.OfBool(startLine, startColumn, false);
                case "null":
                    return JsonValue.OfNull(startLine, startColumn);
                default:
                    throw new JsonSyntaxException(startLine, startColumn, "Das Wort " + word + " steht ohne Anführungszeichen.",
                        "Setze Text in Anführungszeichen: \"" + word + "\". Ohne sind nur true, false und null erlaubt.");
            }
        }
    }
}
