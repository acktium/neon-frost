using System;
using System.Collections.Generic;
using System.IO;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Alle Bilder eines Inhaltsordners in einer Datei. Der Bau legt sie an, weil Windows jede neue Datei beim ersten Lesen
    /// einzeln prüft: Bei 2.500 Bildern dauerte der erste Start sonst über eine Minute. Im Projekt gibt es nur lose Bilder.
    /// </summary>
    public sealed class ImagePack
    {
        public const string FileName = "bilder.pack";
        private const string Ending = ".png";

        private readonly Dictionary<string, byte[]> _images = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        private ImagePack()
        {
        }

        public IEnumerable<string> Paths => _images.Keys;

        /// <summary>Null, wenn der Ordner kein Paket hat.</summary>
        public static ImagePack Open(string folder)
        {
            string file = Path.Combine(folder, FileName);
            if (!File.Exists(file))
            {
                return null;
            }

            var pack = new ImagePack();
            try
            {
                using (var reader = new BinaryReader(new MemoryStream(File.ReadAllBytes(file))))
                {
                    int count = reader.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        string path = reader.ReadString();
                        pack._images.Add(path, reader.ReadBytes(reader.ReadInt32()));
                    }
                }
            }
            catch (IOException error)
            {
                throw new ContentReadException(FileName, "Das Bilderpaket ist beschädigt. Das Spiel neu bauen.", error);
            }

            return pack;
        }

        /// <summary>Packt alle Bilder unter dem Ordner ein und löscht danach die losen. Nur für Kopien, nie für das Projekt.</summary>
        public static int Replace(string folder)
        {
            string[] files = Directory.GetFiles(folder, "*" + Ending, SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            using (var writer = new BinaryWriter(File.Create(Path.Combine(folder, FileName))))
            {
                writer.Write(files.Length);
                foreach (string file in files)
                {
                    byte[] bytes = File.ReadAllBytes(file);
                    writer.Write(ContentPaths.Inside(folder, file));
                    writer.Write(bytes.Length);
                    writer.Write(bytes);
                }
            }

            foreach (string file in files)
            {
                File.Delete(file);
            }

            return files.Length;
        }

        public bool TryRead(string path, out byte[] bytes)
        {
            return _images.TryGetValue(path, out bytes);
        }
    }
}
