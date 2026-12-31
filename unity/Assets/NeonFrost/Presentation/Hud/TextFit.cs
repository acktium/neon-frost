using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Schätzt Textbreiten, bricht Absätze um und verkleinert zu lange Zeilen. Die Schätzung ist eher zu breit als zu schmal,
    /// weil die Schrift erst im Host feststeht.
    /// </summary>
    public static class TextFit
    {
        /// <summary>Kleiner wird Text nie; darunter ist er vom Sofa aus nicht lesbar.</summary>
        public const float MinFontSize = 12f;

        private const float LineFactor = 1.3f;
        private const string Narrow = "iljtfrI.,:;'!|()[] -";
        private const string Wide = "mwMWGOQÖ%@";

        /// <summary>Geschätzte Breite in logischen Pixeln.</summary>
        public static float Width(string text, float fontSize)
        {
            float units = 0f;
            foreach (char c in text)
            {
                units += Narrow.IndexOf(c) >= 0 ? 0.34f : Wide.IndexOf(c) >= 0 ? 0.9f : char.IsUpper(c) ? 0.7f : 0.57f;
            }

            return units * fontSize;
        }

        public static float LineHeight(float fontSize)
        {
            return fontSize * LineFactor;
        }

        /// <summary>Größte Schrift bis wanted, mit der die Zeile in diese Breite passt; nie unter MinFontSize.</summary>
        public static float SizeFor(string text, float width, float wanted)
        {
            float needed = Width(text, wanted);
            return needed <= width ? wanted : Math.Max(MinFontSize, wanted * width / needed);
        }

        /// <summary>Eine Zeile, die bei Bedarf kleiner geschrieben wird.</summary>
        public static UiItem Line(RectF rect, string text, float fontSize, Rgba color, UiAlign align = UiAlign.Left)
        {
            return UiItem.Text(rect, text, SizeFor(text, rect.Width, fontSize), color, align);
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
                        lines.Add(line);
                        longer = word;
                    }

                    line = longer;
                }

                lines.Add(line);
            }

            return lines;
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
