using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Formuliert Grenzen, Einheiten und Wertarten für Meldungen und Feldliste.</summary>
    internal static class FieldRange
    {
        public static string Of(double min, double max)
        {
            return GermanNumber.Format(min) + " bis " + GermanNumber.Format(max);
        }

        /// <summary>Hängt die Einheit an, die im Feldnamen steckt: reloadSeconds ergibt "Nachladezeit in Sekunden".</summary>
        public static string WithUnit(string fieldName, string description)
        {
            string unit = UnitOf(fieldName);
            return unit == null || description.Contains(" in " + unit) ? description : description + " in " + unit;
        }

        public static string KindName(JsonKind kind)
        {
            switch (kind)
            {
                case JsonKind.Bool:
                    return "true oder false";
                case JsonKind.Number:
                    return "eine Zahl ohne Anführungszeichen";
                case JsonKind.Text:
                    return "ein Text in Anführungszeichen";
                case JsonKind.List:
                    return "eine Liste [ ... ]";
                case JsonKind.Object:
                    return "ein Objekt { ... }";
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static string LowerFirst(string name)
        {
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        public static string Join(IReadOnlyList<float> numbers)
        {
            var parts = new string[numbers.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = GermanNumber.Format(numbers[i]);
            }

            return parts.Length == 0 ? "leer" : string.Join("; ", parts);
        }

        private static string UnitOf(string fieldName)
        {
            if (fieldName.EndsWith("PxPerSecond", StringComparison.Ordinal))
            {
                return "Pixeln je Sekunde";
            }

            if (fieldName.EndsWith("Seconds", StringComparison.Ordinal))
            {
                return "Sekunden";
            }

            if (fieldName.EndsWith("Px", StringComparison.Ordinal))
            {
                return "Pixeln";
            }

            return fieldName.EndsWith("Degrees", StringComparison.Ordinal) ? "Grad" : null;
        }
    }
}
