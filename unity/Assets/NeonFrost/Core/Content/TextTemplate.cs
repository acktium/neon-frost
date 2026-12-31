using System;
using System.Collections.Generic;
using System.Text;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Füllt Platzhalter wie {damage} in Beschreibungstexten. Tasten {key:interact} und {hold:interact} bleiben stehen;
    /// sie werden erst beim Anzeigen ersetzt, weil sie vom Gerät und von der Wahl zwischen Halten und Antippen abhängen.
    /// </summary>
    public static class TextTemplate
    {
        private const string KeyPrefix = "key:";
        private const string HoldPrefix = "hold:";
        private const int Decimals = 2;

        /// <summary>
        /// Gibt den gefüllten Text zurück. Unbekannte Platzhalter, offene Klammern (D9) und Ziffern im Rohtext (D8)
        /// landen in problems; der Text enthält dann die Rohfassung der Stelle.
        /// </summary>
        /// <param name="values">Zahlen (int, float, double) oder fertige Texte je Platzhalter.</param>
        public static string Fill(string template, IReadOnlyDictionary<string, object> values,
            string file, int line, string field, ProblemList problems)
        {
            var result = new StringBuilder();
            bool digitReported = false;
            int i = 0;
            while (i < template.Length)
            {
                char c = template[i];
                if (c == '{')
                {
                    int close = template.IndexOf('}', i);
                    if (close < 0)
                    {
                        problems.Add(ProblemFactory.BadPlaceholder(file, line, field, "Klammer { wird nicht geschlossen",
                            KnownNames(values), null));
                        return result.Append(template, i, template.Length - i).ToString();
                    }

                    result.Append(Resolve(template.Substring(i + 1, close - i - 1), values, file, line, field, problems));
                    i = close + 1;
                    continue;
                }

                if (c == '}')
                {
                    problems.Add(ProblemFactory.BadPlaceholder(file, line, field, "Klammer } ohne öffnende {", KnownNames(values), null));
                }
                else if (char.IsDigit(c) && !digitReported)
                {
                    digitReported = true;
                    problems.Add(ProblemFactory.NakedDigit(file, line, field, template, c));
                }

                result.Append(c);
                i++;
            }

            return result.ToString();
        }

        private static string Resolve(string name, IReadOnlyDictionary<string, object> values,
            string file, int line, string field, ProblemList problems)
        {
            string raw = "{" + name + "}";
            if (IsKey(name, KeyPrefix) || IsKey(name, HoldPrefix))
            {
                return raw;
            }

            if (!values.TryGetValue(name, out object value))
            {
                problems.Add(ProblemFactory.BadPlaceholder(file, line, field, raw, KnownNames(values),
                    Suggestion.Find(name, SortedNames(values))));
                return raw;
            }

            switch (value)
            {
                case string text:
                    return text;
                case int whole:
                    return GermanNumber.Format(whole, 0);
                case float single:
                    return GermanNumber.Format(single, Decimals);
                case double number:
                    return GermanNumber.Format(number, Decimals);
                default:
                    throw new ArgumentException("Platzhalter " + raw + " hat einen Wert, der weder Zahl noch Text ist.");
            }
        }

        private static bool IsKey(string name, string prefix)
        {
            return name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length;
        }

        private static List<string> SortedNames(IReadOnlyDictionary<string, object> values)
        {
            var names = new List<string>(values.Keys);
            names.Sort(StringComparer.Ordinal);
            return names;
        }

        private static string KnownNames(IReadOnlyDictionary<string, object> values)
        {
            return values.Count == 0 ? "hier gibt es keine Platzhalter" : "{" + string.Join("}, {", SortedNames(values)) + "}";
        }
    }
}
