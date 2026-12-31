using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Tools.Preview
{
    /// <summary>Lädt die echten Bilder aus Content/sprites bei Bedarf und nennt am Ende, welche fehlten.</summary>
    internal sealed class PictureStore
    {
        private const string GlowEnd = "_glow";

        private readonly string _folder;
        private readonly Dictionary<string, PixelImage> _images = new Dictionary<string, PixelImage>(StringComparer.Ordinal);
        private readonly SortedSet<string> _missing = new SortedSet<string>(StringComparer.Ordinal);

        public PictureStore(string spriteFolder)
        {
            _folder = spriteFolder;
        }

        public IReadOnlyCollection<string> Missing => _missing;

        /// <summary>Farbbild; null, wenn die Datei fehlt.</summary>
        public PixelImage Color(SpriteRef sprite)
        {
            PixelImage image = Load(sprite.Key);
            if (image == null)
            {
                _missing.Add(sprite.Key);
            }

            return image;
        }

        /// <summary>Leuchtebene; null, wenn das Bild keine hat.</summary>
        public PixelImage Glow(SpriteRef sprite)
        {
            return Load(sprite.Key + GlowEnd);
        }

        private PixelImage Load(string key)
        {
            if (!_images.TryGetValue(key, out PixelImage image))
            {
                string path = Path.Combine(_folder, key + ".png");
                image = File.Exists(path) ? PngFile.Read(File.ReadAllBytes(path), key) : null;
                _images.Add(key, image);
            }

            return image;
        }
    }
}
