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
        private readonly ImagePack images;

        public DirectoryContentSource(string rootFolder)
        {
            root = Path.GetFullPath(rootFolder);
            if (!Directory.Exists(root))
            {
                throw new ContentReadException("", "Der Inhaltsordner fehlt.");
            }

            foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                files.Add(ContentPaths.Inside(root, file));
            }

            images = OpenImages(root);
            if (images != null)
            {
                files.UnionWith(images.Paths);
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

        /// <summary>Ein Bild, aus dem Paket des fertigen Spiels oder als lose Datei.</summary>
        public byte[] ReadImage(string path)
        {
            if (!Exists(path))
            {
                throw new ContentReadException(path, "Das Bild fehlt im Inhaltsordner.");
            }

            return images != null && images.TryRead(path, out byte[] bytes) ? bytes : File.ReadAllBytes(Path.Combine(root, path));
        }

        private static ImagePack OpenImages(string root)
        {
            try
            {
                return ImagePack.Open(root);
            }
            catch (IOException error)
            {
                throw new ContentReadException(ImagePack.FileName, "Das Bilderpaket ist beschädigt. Das Spiel neu bauen.", error);
            }
        }

        public bool Exists(string path)
        {
            return files.Contains(path);
        }
    }
}
