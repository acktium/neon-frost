using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Presentation.Frame;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>
    /// Lädt alle Bilder aus Content/sprites und packt sie samt Leuchtebenen in möglichst eine große Fläche: Jeder Wechsel der
    /// Fläche kostet beim Zeichnen Zeit.
    /// Der Index eines Bildes ist derselbe wie im SpriteCatalog von GameApp.
    /// </summary>
    internal sealed class SpriteStore
    {
        private const int AtlasSize = 4096;

        // Ein Rand aus den eigenen Randpixeln: Ohne ihn blitzen zwischen Kacheln Striche des Nachbarbildes auf.
        private const int Border = 1;

        private readonly IReadOnlyList<SpriteDef> _defs;
        private readonly Sprite[] _colors;
        private readonly Sprite[] _glows;

        public SpriteStore(SpriteCatalogDef catalog, ContentFolder folder)
        {
            _defs = catalog.Sprites;
            var packer = new AtlasPacker(AtlasSize);
            var pages = new List<Texture2D>();
            _colors = LoadAll(folder, "", false, packer, pages);
            _glows = LoadAll(folder, "_glow", true, packer, pages);
            pages.ForEach(page => page.Apply(false, true));
        }

        public Sprite Color(SpriteRef sprite) => _colors[sprite.Index];

        /// <summary>Leuchtebene oder null.</summary>
        public Sprite Glow(SpriteRef sprite) => _glows[sprite.Index];

        public SpriteDef Def(SpriteRef sprite)
        {
            return sprite.Exists
                ? _defs[sprite.Index]
                : throw new InvalidOperationException("Der Bildplan enthält einen Eintrag ohne Bild.");
        }

        private static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
        }

        // Der Anker darf außerhalb des Bildes liegen; Unity erlaubt dafür Werte unter 0 und über 1.
        private static Sprite Cut(Texture2D texture, Rect rect, SpriteDef def)
        {
            var pivot = new Vector2(def.AnchorX / def.Width, 1f - def.AnchorY / def.Height);
            return Sprite.Create(texture, rect, pivot, WorldUnits.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private Sprite[] LoadAll(ContentFolder folder, string ending, bool onlyGlow, AtlasPacker packer, List<Texture2D> pages)
        {
            var sprites = new Sprite[_defs.Count];
            Texture2D reader = NewTexture(1, 1);
            foreach (int index in ByHeight(onlyGlow))
            {
                SpriteDef def = _defs[index];
                Color32[] pixels = Read(reader, folder.SpriteFile(def.Id + ending), def, ending);
                (int Page, int X, int Y) place = packer.Place(def.Width + Border * 2, def.Height + Border * 2);
                if (place.Page == pages.Count)
                {
                    pages.Add(NewPage());
                }

                Texture2D page = pages[place.Page];
                page.SetPixels32(place.X, place.Y, def.Width + Border * 2, def.Height + Border * 2,
                    WithBorder(pixels, def.Width, def.Height));
                sprites[index] = Cut(page, new Rect(place.X + Border, place.Y + Border, def.Width, def.Height), def);
            }

            UnityEngine.Object.Destroy(reader);
            return sprites;
        }

        private List<int> ByHeight(bool onlyGlow)
        {
            var order = new List<int>(_defs.Count);
            for (int i = 0; i < _defs.Count; i++)
            {
                if (!onlyGlow || _defs[i].HasGlow)
                {
                    order.Add(i);
                }
            }

            order.Sort((a, b) => _defs[a].Height != _defs[b].Height ? _defs[b].Height.CompareTo(_defs[a].Height) : a.CompareTo(b));
            return order;
        }

        private static Texture2D NewPage()
        {
            Texture2D page = NewTexture(AtlasSize, AtlasSize);
            page.SetPixels32(new Color32[AtlasSize * AtlasSize]);
            return page;
        }

        private static Color32[] Read(Texture2D reader, string file, SpriteDef def, string ending)
        {
            if (!File.Exists(file))
            {
                throw new FileNotFoundException("Das Bild " + def.Id + ending + ".png steht in sprites.json, fehlt aber im Ordner.");
            }

            if (!reader.LoadImage(File.ReadAllBytes(file)) || reader.width != def.Width || reader.height != def.Height)
            {
                throw new InvalidDataException("Das Bild " + def.Id + ending + ".png ist beschädigt oder nicht " + def.Width + " x "
                    + def.Height + " groß, wie sprites.json sagt.");
            }

            return reader.GetPixels32();
        }

        private static Color32[] WithBorder(Color32[] pixels, int width, int height)
        {
            int fullWidth = width + Border * 2;
            int fullHeight = height + Border * 2;
            var full = new Color32[fullWidth * fullHeight];
            for (int y = 0; y < fullHeight; y++)
            {
                int row = Mathf.Clamp(y - Border, 0, height - 1) * width;
                for (int x = 0; x < fullWidth; x++)
                {
                    full[y * fullWidth + x] = pixels[row + Mathf.Clamp(x - Border, 0, width - 1)];
                }
            }

            return full;
        }
    }
}
