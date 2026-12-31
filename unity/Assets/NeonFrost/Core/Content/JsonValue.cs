using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Nennt die Arten von Werten, die in einer JSON-Datei stehen können.</summary>
    public enum JsonKind
    {
        Null,
        Bool,
        Number,
        Text,
        List,
        Object
    }

    /// <summary>Hält ein benanntes Feld eines JSON-Objekts samt der Stelle seines Namens.</summary>
    public sealed class JsonMember
    {
        public JsonMember(string name, int line, int column, JsonValue value)
        {
            Name = name;
            Line = line;
            Column = column;
            Value = value;
        }

        public string Name { get; }
        public int Line { get; }
        public int Column { get; }
        public JsonValue Value { get; }
    }

    /// <summary>Hält einen unveränderlichen JSON-Wert und weiß, in welcher Zeile und Spalte er beginnt (ab 1 gezählt).</summary>
    public sealed class JsonValue
    {
        private readonly double number;
        private readonly bool flag;
        private readonly string text;

        private JsonValue(JsonKind kind, int line, int column, double number, bool flag, string text,
            IReadOnlyList<JsonValue> items, IReadOnlyList<JsonMember> members)
        {
            Kind = kind;
            Line = line;
            Column = column;
            this.number = number;
            this.flag = flag;
            this.text = text;
            Items = items;
            Members = members;
        }

        public JsonKind Kind { get; }
        public int Line { get; }
        public int Column { get; }

        /// <summary>Einträge einer Liste; bei anderen Arten leer.</summary>
        public IReadOnlyList<JsonValue> Items { get; }

        /// <summary>Felder eines Objekts in der Reihenfolge der Datei; bei anderen Arten leer.</summary>
        public IReadOnlyList<JsonMember> Members { get; }

        public double Number => Kind == JsonKind.Number ? number : throw WrongKind(JsonKind.Number);
        public bool Bool => Kind == JsonKind.Bool ? flag : throw WrongKind(JsonKind.Bool);
        public string Text => Kind == JsonKind.Text ? text : throw WrongKind(JsonKind.Text);

        public static JsonValue OfNull(int line, int column)
        {
            return Create(JsonKind.Null, line, column);
        }

        public static JsonValue OfBool(int line, int column, bool value)
        {
            return Create(JsonKind.Bool, line, column, flag: value);
        }

        public static JsonValue OfNumber(int line, int column, double value)
        {
            return Create(JsonKind.Number, line, column, number: value);
        }

        public static JsonValue OfText(int line, int column, string value)
        {
            return Create(JsonKind.Text, line, column, text: value);
        }

        public static JsonValue OfList(int line, int column, IReadOnlyList<JsonValue> items)
        {
            return Create(JsonKind.List, line, column, items: items);
        }

        public static JsonValue OfObject(int line, int column, IReadOnlyList<JsonMember> members)
        {
            return Create(JsonKind.Object, line, column, members: members);
        }

        /// <summary>Sucht ein Feld nach Namen (Groß- und Kleinschreibung zählt); null, wenn es fehlt.</summary>
        public JsonMember Find(string name)
        {
            foreach (JsonMember member in Members)
            {
                if (member.Name == name)
                {
                    return member;
                }
            }

            return null;
        }

        /// <summary>Kurze deutsche Beschreibung für Fehlermeldungen.</summary>
        public string Describe()
        {
            switch (Kind)
            {
                case JsonKind.Null:
                    return "null";
                case JsonKind.Bool:
                    return flag ? "true" : "false";
                case JsonKind.Number:
                    return GermanNumber.Format(number);
                case JsonKind.Text:
                    return "\"" + (text.Length > 60 ? text.Substring(0, 57) + "..." : text) + "\"";
                case JsonKind.List:
                    return Items.Count == 1 ? "eine Liste mit 1 Eintrag" : "eine Liste mit " + Items.Count + " Einträgen";
                default:
                    return "ein Objekt { ... }";
            }
        }

        private static JsonValue Create(JsonKind kind, int line, int column, double number = 0d, bool flag = false,
            string text = null, IReadOnlyList<JsonValue> items = null, IReadOnlyList<JsonMember> members = null)
        {
            return new JsonValue(kind, line, column, number, flag, text,
                items ?? Array.Empty<JsonValue>(), members ?? Array.Empty<JsonMember>());
        }

        private InvalidOperationException WrongKind(JsonKind wanted)
        {
            return new InvalidOperationException("JSON-Wert in Zeile " + Line + " ist " + Kind + ", gelesen als " + wanted + ".");
        }
    }
}
