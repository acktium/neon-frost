using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Liest Inhalte aus einem Ordner. Die Dateiliste entsteht einmal beim Anlegen; wer neu laden will, legt eine neue Quelle an.
    /// </summary>
    public sealed class DirectoryContentSource : IContentSource
    {
        private readonly string root;
        private readonly HashSet<string> files = new HashSet<string>(StringComparer.Ordinal);

        public DirectoryContentSource(string rootFolder)
        {
            root = Path.GetFullPath(rootFolder);
            if (!Directory.Exists(root))
            {
                throw new ContentReadException("", "Der Inhaltsordner fehlt.");
            }

            int prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length + 1;
            foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                files.Add(file.Substring(prefix).Replace(Path.DirectorySeparatorChar, '/'));
            }
        }

        public IReadOnlyList<string> ListFiles(string folder, string extension)
        {
            return ContentPaths.Select(files, folder, extension);
        }

        public string ReadText(string path)
        {
            if (!Exists(path))
            {
                throw new ContentReadException(path, "Die Datei gibt es nicht (Groß- und Kleinschreibung zählt).");
            }

            try
            {
                // Strenges UTF-8: Eine Datei in alter Windows-Kodierung soll auffallen, statt kaputte Umlaute zu zeigen.
                return File.ReadAllText(Path.Combine(root, path), new UTF8Encoding(false, true));
            }
            catch (DecoderFallbackException error)
            {
                throw new ContentReadException(path, "Die Datei ist nicht als UTF-8 gespeichert.", error);
            }
            catch (IOException error)
            {
                throw new ContentReadException(path, "Die Datei ist gesperrt oder beschädigt.", error);
            }
            catch (UnauthorizedAccessException error)
            {
                throw new ContentReadException(path, "Für die Datei fehlen die Leserechte.", error);
            }
        }

        public bool Exists(string path)
        {
            return files.Contains(path);
        }
    }
}
