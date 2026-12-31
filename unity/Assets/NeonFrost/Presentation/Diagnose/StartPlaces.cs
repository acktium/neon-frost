using System;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;

namespace NeonFrost.Presentation.Diagnose
{
    /// <summary>Beschreibt eine Änderung an den Inhalten: in welcher Datei, welches Muster, wodurch ersetzt.</summary>
    public struct ContentEdit
    {
        public string File, Pattern, Text;

        public ContentEdit(string file, string pattern, string text)
        {
            File = file;
            Pattern = pattern;
            Text = text;
        }
    }

    /// <summary>Stellt Inhalte für den Bildtest: andere Startpunkte, anderes Wetter. Im Ordner bleibt alles, wie es ist.</summary>
    public static class StartPlaces
    {
        /// <summary>Andere Startpunkte einer Karte, in ganzen Weltpixeln.</summary>
        public static ContentEdit Move(string level, (int X, int Y) big, (int X, int Y) small)
        {
            return new ContentEdit("/" + level + ".json", "\"startPoints\"\\s*:\\s*\\[[^\\]]*\\]",
                "\"startPoints\": [" + Point("big", big) + ", " + Point("small", small) + "]");
        }

        /// <summary>Kopie aller Inhalte mit diesen Änderungen. Eine, die nichts trifft, ist ein Fehler im Bildtest.</summary>
        public static IContentSource Edit(IContentSource source, params ContentEdit[] edits)
        {
            var copy = new MemoryContentSource();
            int hits = 0;
            foreach (string path in source.ListFiles("", ""))
            {
                // Von Bildern und Klängen will der Lader nur wissen, ob es sie gibt.
                string text = path.EndsWith(".json", StringComparison.Ordinal) ? source.ReadText(path) : "";
                foreach (ContentEdit edit in edits)
                {
                    if (path.EndsWith(edit.File, StringComparison.Ordinal) && Regex.IsMatch(text, edit.Pattern))
                    {
                        text = Regex.Replace(text, edit.Pattern, edit.Text);
                        hits++;
                    }
                }

                copy.With(path, text);
            }

            return hits == edits.Length ? copy : throw new ArgumentException("Eine Änderung an den Inhalten trifft keine Datei.");
        }

        private static string Point(string player, (int X, int Y) place)
        {
            return "{\"player\": \"" + player + "\", \"xPx\": " + place.X + ", \"yPx\": " + place.Y + "}";
        }
    }
}
