using System;
using System.Collections.Generic;
using System.Globalization;

namespace NeonFrost.Tools.Measure
{
    /// <summary>Sammelt Messwerte und nennt Mittel, 90. und 99. Hundertstel und Höchstwert.</summary>
    internal sealed class Series
    {
        private readonly List<float> values = new List<float>();
        private bool isSorted;

        public int Count => values.Count;

        public float Mean
        {
            get
            {
                double sum = 0d;
                foreach (float value in values)
                {
                    sum += value;
                }

                return values.Count == 0 ? 0f : (float)(sum / values.Count);
            }
        }

        public float Max => At(1f);

        public void Add(float value)
        {
            values.Add(value);
            isSorted = false;
        }

        /// <summary>Alle Messungen mehrerer Reihen in einer: Eine lange Partie zählt mehr als eine kurze.</summary>
        public static Series Pool(IEnumerable<Series> parts)
        {
            var all = new Series();
            foreach (Series part in parts)
            {
                all.values.AddRange(part.values);
            }

            return all;
        }

        /// <summary>Unter diesem Wert liegt der genannte Anteil aller Messungen; 0 ohne Messung.</summary>
        public float At(float share)
        {
            if (values.Count == 0)
            {
                return 0f;
            }

            if (!isSorted)
            {
                values.Sort();
                isSorted = true;
            }

            return values[Math.Min(values.Count - 1, (int)(share * values.Count))];
        }

        /// <summary>"Mittel / 90 % / höchstens" mit Komma.</summary>
        public string Describe()
        {
            return Number(Mean) + " / " + Number(At(0.9f)) + " / " + Number(Max);
        }

        public static string Number(float value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
        }
    }
}
