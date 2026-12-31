using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Hält Inhalte im Speicher, damit Tests ohne Dateien auskommen.</summary>
    public sealed class MemoryContentSource : IContentSource
    {
        private readonly Dictionary<string, string> files = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Legt eine Datei an oder ersetzt sie; gibt die Quelle zurück, damit sich Aufrufe verketten lassen.</summary>
        public MemoryContentSource With(string path, string text)
        {
            files[path] = text;
            return this;
        }

        public IReadOnlyList<string> ListFiles(string folder, string extension)
        {
            return ContentPaths.Select(files.Keys, folder, extension);
        }

        public string ReadText(string path)
        {
            return files.TryGetValue(path, out string text)
                ? text
                : throw new ContentReadException(path, "Die Datei gibt es nicht (Groß- und Kleinschreibung zählt).");
        }

        public bool Exists(string path)
        {
            return files.ContainsKey(path);
        }
    }
}
