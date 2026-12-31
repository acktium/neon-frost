using System.Collections.Generic;
using NeonFrost.Core.Defs;

namespace NeonFrost.Core.Content
{
    /// <summary>Hält einen Eintrag einer Texttabelle: ein Text oder mehrere Fassungen.</summary>
    public readonly struct TextEntry
    {
        public readonly string Name;
        public readonly int Line;
        public readonly IReadOnlyList<string> Texts;

        public TextEntry(string name, int line, IReadOnlyList<string> texts)
        {
            Name = name;
            Line = line;
            Texts = texts;
        }
    }

    /// <summary>
    /// Ergänzt den FieldReader um seltenere Formen: Tabellen mit freien Kennungen, Zeilen aus Zahlen, Farben und Felder,
    /// in denen null erlaubt ist. Grenzen, Meldungen und Feldliste laufen über dieselben Wege wie dort.
    /// </summary>
    public static class FieldReaderExtensions
    {
        private const string MapHint = "ein Objekt mit einem Eintrag je Kennung";

        /// <summary>Tabelle "Kennung: Objekt"; in der Feldliste steht die Kennung als &lt;kennung&gt;.</summary>
        public static IReadOnlyList<KeyValuePair<string, FieldReader>> ObjectMap(this FieldReader reader, string name,
            int minCount, int maxCount, string description)
        {
            var result = new List<KeyValuePair<string, FieldReader>>();
            foreach (JsonMember member in Members(reader, name, "Objekt-Tabelle", minCount, maxCount, description))
            {
                string path = name + "." + member.Name;
                JsonValue value = reader.Access.CheckKind(member.Value, JsonKind.Object, reader.PathOf(path), description);
                if (value != null)
                {
                    result.Add(new KeyValuePair<string, FieldReader>(member.Name,
                        reader.AddChild(value, path, name + ".<kennung>", false)));
                }
            }

            return result;
        }

        /// <summary>Tabelle "Kennung: Text".</summary>
        public static IReadOnlyList<KeyValuePair<string, string>> TextMap(this FieldReader reader, string name,
            int minCount, int maxCount, string description)
        {
            var result = new List<KeyValuePair<string, string>>();
            foreach (JsonMember member in Members(reader, name, "Text-Tabelle", minCount, maxCount, description))
            {
                string path = reader.PathOf(name + "." + member.Name);
                JsonValue value = reader.Access.CheckKind(member.Value, JsonKind.Text, path, description);
                result.Add(new KeyValuePair<string, string>(member.Name, reader.Access.CheckNotEmpty(value, path, description)));
            }

            return result;
        }

        /// <summary>Tabelle "Kennung: Liste von Texten"; jede Liste hat mindestens einen Text.</summary>
        public static IReadOnlyList<TextEntry> TextListMap(this FieldReader reader, string name, int minCount, int maxCount,
            string description)
        {
            var result = new List<TextEntry>();
            foreach (JsonMember member in Members(reader, name, "Textlisten-Tabelle", minCount, maxCount, description))
            {
                string path = reader.PathOf(name + "." + member.Name);
                JsonValue list = reader.Access.CheckKind(member.Value, JsonKind.List, path, description);
                if (list == null)
                {
                    continue;
                }

                if (list.Items.Count == 0)
                {
                    reader.Context.Problems.Add(ProblemFactory.BadCount(reader.File, list.Line, path, 0, "mindestens 1", description));
                }

                var texts = new List<string>();
                for (int i = 0; i < list.Items.Count; i++)
                {
                    string itemPath = path + "[" + i + "]";
                    JsonValue text = reader.Access.CheckKind(list.Items[i], JsonKind.Text, itemPath, description);
                    texts.Add(reader.Access.CheckNotEmpty(text, itemPath, description));
                }

                result.Add(new TextEntry(member.Name, member.Line, texts));
            }

            return result;
        }

        /// <summary>Tabelle "Kennung: Zahl"; die Kennungen sind Verweise auf targetKind.</summary>
        public static IReadOnlyDictionary<string, int> IntMap(this FieldReader reader, string name, string targetKind,
            int min, int max, string description)
        {
            var result = new Dictionary<string, int>();
            string range = FieldRange.Of(min, max);
            foreach (JsonMember member in Members(reader, name, "Zahlen-Tabelle", 1, int.MaxValue, description))
            {
                string path = reader.PathOf(name + "." + member.Name);
                JsonValue value = reader.Access.CheckKind(member.Value, JsonKind.Number, path, description);
                if (value != null)
                {
                    result[member.Name] = (int)reader.Access.CheckFloat(value, min, max, path, range, description, null);
                    reader.Context.References.Add(new KeyReference(targetKind, member.Name, reader.File, member.Line, path));
                }
            }

            return result;
        }

        /// <summary>Liste von Zeilen mit je columns Zahlen, zum Beispiel Rechtecke [links, oben, breit, hoch].</summary>
        public static IReadOnlyList<IReadOnlyList<float>> FloatRows(this FieldReader reader, string name, int columns,
            float min, float max, int minCount, int maxCount, string description)
        {
            return ReadRows(reader, name, columns, min, max, minCount, maxCount, null, description);
        }

        /// <summary>Wie FloatRows, aber freiwillig: leer, wenn das Feld fehlt.</summary>
        public static IReadOnlyList<IReadOnlyList<float>> FloatRowsOrEmpty(this FieldReader reader, string name, int columns,
            float min, float max, int maxCount, string description)
        {
            return ReadRows(reader, name, columns, min, max, 0, maxCount, "leer", description);
        }

        /// <summary>Liste ganzer Zahlen.</summary>
        public static IReadOnlyList<int> IntList(this FieldReader reader, string name, int min, int max, int minCount, int maxCount,
            string description)
        {
            IReadOnlyList<float> numbers = reader.FloatList(name, min, max, minCount, maxCount, description);
            var result = new int[numbers.Count];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = (int)numbers[i];
                if (result[i] != numbers[i])
                {
                    reader.Context.Problems.Add(ProblemFactory.WrongType(reader.File, reader.LineOf(name),
                        reader.PathOf(name) + "[" + i + "]", GermanNumber.Format(numbers[i]), "eine ganze Zahl", description));
                }
            }

            return result;
        }

        /// <summary>Liste von Werten eines Enums, geschrieben wie bei FieldReader.Enum.</summary>
        public static IReadOnlyList<T> EnumList<T>(this FieldReader reader, string name, int minCount, int maxCount,
            string description) where T : struct, System.Enum
        {
            string[] names = System.Enum.GetNames(typeof(T));
            string[] choices = System.Array.ConvertAll(names, FieldRange.LowerFirst);
            var result = new List<T>();
            foreach (string text in reader.TextList(name, minCount, maxCount, description + " (" + string.Join(", ", choices) + ")"))
            {
                int index = System.Array.IndexOf(choices, text);
                if (index >= 0)
                {
                    result.Add((T)System.Enum.Parse(typeof(T), names[index]));
                    continue;
                }

                reader.Context.Problems.Add(ProblemFactory.UnknownValue(reader.File, reader.LineOf(name), reader.PathOf(name), text,
                    string.Join(", ", choices), description, Suggestion.Find(text, choices)));
            }

            return result;
        }

        /// <summary>Verweis, der ausdrücklich null sein darf; null heißt "gibt es nicht".</summary>
        public static string KeyOrNull(this FieldReader reader, string name, string targetKind, string description)
        {
            if (!reader.Access.IsNull(name))
            {
                return reader.Key(name, targetKind, description + " oder null");
            }

            reader.Access.Accept(name);
            return null;
        }

        /// <summary>Pflichtfarbe "#rrggbb".</summary>
        public static ColorRgb Color(this FieldReader reader, string name, string description)
        {
            return ParseColor(reader, name, reader.Text(name, description + " als #rrggbb"), description);
        }

        /// <summary>Wie Color; fehlt das Feld, gilt die andere Farbe.</summary>
        public static ColorRgb ColorOr(this FieldReader reader, string name, ColorRgb fallback, string description)
        {
            string text = reader.TextOr(name, "", description + " als #rrggbb");
            return text.Length == 0 ? fallback : ParseColor(reader, name, text, description);
        }

        /// <summary>Liste von Farben "#rrggbb".</summary>
        public static IReadOnlyList<ColorRgb> ColorList(this FieldReader reader, string name, int minCount, int maxCount,
            string description)
        {
            IReadOnlyList<string> texts = reader.TextList(name, minCount, maxCount, description + " als #rrggbb");
            var result = new ColorRgb[texts.Count];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = ParseColor(reader, name, texts[i], description);
            }

            return result;
        }

        private static ColorRgb ParseColor(FieldReader reader, string name, string text, string description)
        {
            if (ColorRgb.TryParse(text, out ColorRgb color) || string.IsNullOrWhiteSpace(text))
            {
                return color;
            }

            reader.Context.Problems.Add(ProblemFactory.WrongType(reader.File, reader.LineOf(name), reader.PathOf(name),
                "\"" + text + "\"", "eine Farbe wie \"#ff8030\"", description));
            return color;
        }

        private static IReadOnlyList<JsonMember> Members(FieldReader reader, string name, string type, int minCount, int maxCount,
            string description)
        {
            JsonValue map = reader.Access.Take(name, JsonKind.Object, type, MapHint, null, description);
            if (map == null)
            {
                return System.Array.Empty<JsonMember>();
            }

            if (map.Members.Count < minCount || map.Members.Count > maxCount)
            {
                reader.Context.Problems.Add(ProblemFactory.BadCount(reader.File, map.Line, reader.PathOf(name), map.Members.Count,
                    FieldAccess.Count(minCount, maxCount), description));
            }

            return map.Members;
        }

        private static IReadOnlyList<IReadOnlyList<float>> ReadRows(FieldReader reader, string name, int columns,
            float min, float max, int minCount, int maxCount, string fallbackText, string description)
        {
            string itemRange = FieldRange.Of(min, max);
            string range = FieldAccess.Count(minCount, maxCount) + " Zeilen aus je " + columns + " Zahlen, je " + itemRange;
            var result = new List<IReadOnlyList<float>>();
            foreach (FieldEntry row in reader.Access.TakeList(name, JsonKind.List, "Zahlen-Zeilen", range, fallbackText,
                minCount, maxCount, description))
            {
                if (row.Value.Items.Count != columns)
                {
                    reader.Context.Problems.Add(ProblemFactory.BadCount(reader.File, row.Value.Line, row.Path, row.Value.Items.Count,
                        columns.ToString(), description));
                    continue;
                }

                result.Add(ReadRow(reader, row, min, max, itemRange, description));
            }

            return result;
        }

        private static float[] ReadRow(FieldReader reader, FieldEntry row, float min, float max, string range, string description)
        {
            var numbers = new float[row.Value.Items.Count];
            for (int i = 0; i < numbers.Length; i++)
            {
                string path = row.Path + "[" + i + "]";
                JsonValue number = reader.Access.CheckKind(row.Value.Items[i], JsonKind.Number, path, description);
                if (number != null)
                {
                    numbers[i] = reader.Access.CheckFloat(number, min, max, path, range, description, null);
                }
            }

            return numbers;
        }
    }
}
