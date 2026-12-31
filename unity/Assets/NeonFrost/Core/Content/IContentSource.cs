using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Liefert Inhaltsdateien, gleich ob von der Platte oder aus dem Speicher. Pfade beginnen unterhalb von Content,
    /// trennen mit Schrägstrich und unterscheiden Groß- und Kleinschreibung auf jedem Betriebssystem.
    /// </summary>
    public interface IContentSource
    {
        /// <summary>
        /// Alle Dateien im Ordner und seinen Unterordnern mit dieser Endung (".json"), aufsteigend sortiert.
        /// Ordner und Dateien, die mit einem Unterstrich beginnen, sind Vorlagen und fehlen in der Liste.
        /// </summary>
        IReadOnlyList<string> ListFiles(string folder, string extension);

        /// <summary>Der Text der Datei (UTF-8). Lässt sie sich nicht lesen, folgt eine ContentReadException.</summary>
        string ReadText(string path);

        bool Exists(string path);
    }

    /// <summary>Meldet auf Deutsch, warum eine Inhaltsdatei nicht gelesen werden konnte.</summary>
    public sealed class ContentReadException : Exception
    {
        public ContentReadException(string path, string reason, Exception inner = null)
            : base(reason, inner)
        {
            Path = path;
        }

        public string Path { get; }
    }
}
