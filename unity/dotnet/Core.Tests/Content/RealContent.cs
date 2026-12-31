using System;
using System.IO;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Content
{
    /// <summary>Findet den echten Inhaltsordner und lädt ihn; Tests können ihn in den Speicher kopieren und dort beschädigen.</summary>
    internal static class RealContent
    {
        private const string Folder = "Content";
        private const string FirstVariant = "_v01.json";

        /// <summary>Der Ordner unity, gesucht von der Testdatei aus aufwärts, damit kein fester Pfad nötig ist.</summary>
        public static string UnityRoot
        {
            get
            {
                var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
                while (folder != null && !File.Exists(Path.Combine(folder.FullName, Folder, "tuning", "calm.json")))
                {
                    folder = folder.Parent;
                }

                return folder?.FullName ?? throw new DirectoryNotFoundException("Über der Testdatei liegt kein Ordner Content.");
            }
        }

        public static string ContentFolder => Path.Combine(UnityRoot, Folder);

        public static ContentDb Load(FieldCatalog catalog = null)
        {
            ContentLoadResult result = ContentLoader.Load(new DirectoryContentSource(ContentFolder), catalog);
            Assert.That(result.Problems.Format(), Is.Empty);
            return result.Db;
        }

        /// <summary>
        /// Kopiert alle JSON-Dateien, von den Karten aber nur die erste je Ebene, sonst dauerte jeder Test eine Sekunde.
        /// Bilder und Klänge stehen nur mit leerem Text da: Der Lader fragt bloß, ob es sie gibt.
        /// </summary>
        public static MemoryContentSource InMemory()
        {
            var memory = new MemoryContentSource();
            string root = ContentFolder;
            foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                string path = file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                if (path.StartsWith("levels/", StringComparison.Ordinal) && !path.EndsWith(FirstVariant, StringComparison.Ordinal))
                {
                    continue;
                }

                string text = path.EndsWith(".json", StringComparison.Ordinal) ? File.ReadAllText(file) : "";
                memory.With(path, path.StartsWith("floors/", StringComparison.Ordinal) ? KeepFirstLevel(text) : text);
            }

            return memory;
        }

        private static string KeepFirstLevel(string floor)
        {
            return Regex.Replace(floor, "\"levels\": \\[(\"[^\"]+\")[^\\]]*\\]", "\"levels\": [$1]");
        }

        /// <summary>
        /// Setzt das erste Feld dieses Namens auf einen anderen JSON-Wert, gleich welcher Wert dort stand:
        /// Eine geänderte Balance-Zahl darf keinen Test umwerfen.
        /// </summary>
        public static MemoryContentSource WithField(string path, string field, string json)
        {
            MemoryContentSource memory = InMemory();
            var pattern = new Regex("(\"" + Regex.Escape(field) + "\": )(\"[^\"]*\"|[^,\\s]+)");
            string text = memory.ReadText(path);
            Assert.That(pattern.IsMatch(text), Is.True, "Das Feld " + field + " gibt es nicht in " + path);
            return memory.With(path, pattern.Replace(text, match => match.Groups[1].Value + json, 1));
        }

        /// <summary>Ersetzt eine Stelle in einer Datei und stellt sicher, dass es sie wirklich gab.</summary>
        public static MemoryContentSource Damaged(string path, string original, string replacement)
        {
            MemoryContentSource memory = InMemory();
            string text = memory.ReadText(path);
            Assert.That(text, Does.Contain(original), "Der Test beschädigt eine Stelle, die es nicht mehr gibt.");
            return memory.With(path, text.Replace(original, replacement));
        }
    }
}
