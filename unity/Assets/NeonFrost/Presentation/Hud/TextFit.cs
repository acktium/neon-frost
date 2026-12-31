using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Misst Textbreiten nach der Spielschrift, bricht Absätze um und verkleinert zu lange Zeilen. Ein kleiner Zuschlag fängt
    /// auf, dass Unity Zeichen auf ganze Pixel rundet.
    /// </summary>
    public static class TextFit
    {
        /// <summary>Kleiner wird Text nie; darunter ist er vom Sofa aus nicht lesbar.</summary>
        public const float MinFontSize = 12f;

        private const float LineFactor = 1.3f;
        private const float Reserve = 1.03f;

        // Fett zieht Unity jedes Zeichen um ein Vierundzwanzigstel der Schriftgröße auseinander.
        private const int BoldExtra = 42;

        /// <summary>Breite in logischen Pixeln samt Zuschlag.</summary>
        public static float Width(string text, float fontSize, bool isBold = false)
        {
            int units = isBold ? text.Length * BoldExtra : 0;
            foreach (char c in text)
            {
                units += FontWidths.Of(c);
            }

            return units * fontSize * Reserve / 1000f;
        }

        public static float LineHeight(float fontSize)
        {
            return fontSize * LineFactor;
        }

        /// <summary>Größte Schrift bis wanted, mit der die Zeile in diese Breite passt; nie unter MinFontSize.</summary>
        public static float SizeFor(string text, float width, float wanted, bool isBold = false)
        {
            float needed = Width(text, wanted, isBold);
            return needed <= width ? wanted : Math.Max(MinFontSize, wanted * width / needed);
        }

        /// <summary>Eine Zeile, die bei Bedarf kleiner geschrieben wird.</summary>
        public static UiItem Line(RectF rect, string text, float fontSize, Rgba color, UiAlign align = UiAlign.Left,
            bool isBold = false)
        {
            return UiItem.Text(rect, text, SizeFor(text, rect.Width, fontSize, isBold), color, align, isBold);
        }

        /// <summary>Bricht einen Text an Leerzeichen um. Nur aufrufen, wenn sich der Text ändert, und das Ergebnis behalten.</summary>
        public static List<string> Wrap(string text, float width, float fontSize)
        {
            var lines = new List<string>();
            foreach (string paragraph in text.Split('\n'))
            {
                string line = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string longer = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Width(longer, fontSize) > width)
                    {
                        // "2 s" und "55 %" bleiben zusammen, sonst stünde die Einheit allein in der nächsten Zeile.
                        int number = IsUnit(word) ? line.LastIndexOf(' ') : -1;
                        bool takesNumber = number > 0 && char.IsDigit(line[line.Length - 1]);
                        lines.Add(takesNumber ? line.Substring(0, number) : line);
                        longer = takesNumber ? line.Substring(number + 1) + " " + word : word;
                    }

                    line = longer;
                }

                lines.Add(line);
            }

            return lines;
        }

        private static bool IsUnit(string word)
        {
            return word.TrimEnd('.', ',').Length <= 2;
        }

        /// <summary>Schreibt umgebrochene Zeilen untereinander und gibt die Unterkante zurück.</summary>
        public static float PaintLines(List<UiItem> target, IReadOnlyList<string> lines, RectF area, float fontSize, Rgba color,
            UiAlign align = UiAlign.Left)
        {
            float height = LineHeight(fontSize);
            float top = area.Top;
            for (int i = 0; i < lines.Count; i++)
            {
                target.Add(UiItem.Text(new RectF(area.X, top, area.Width, height), lines[i], fontSize, color, align));
                top += height;
            }

            return top;
        }
    }
}
