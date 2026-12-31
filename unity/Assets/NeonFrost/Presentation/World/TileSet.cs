using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Findet zu jeder Kachel ihr Bild im Kachelsatz des Viertels. Welche Fassung und Wandfarbe eine Kachel zeigt, folgt
    /// allein aus ihrem Ort und ist darum in jeder Partie dieselbe.
    /// </summary>
    internal sealed class TileSet
    {
        private const int MaxVariants = 16;
        private const int CrownMasks = 16;

        // Die ersten vier Bodenbilder sind ruhig; die übrigen tragen Details und kommen nur ab und zu vor.
        private const uint PlainGrounds = 4;
        private const uint CommonDetailEvery = 6;
        private const uint ThemedDetailEvery = 13;

        // Jede fünfte Wandfläche trägt ein Detail (Rohr, Plakat, Lüfter).
        private const uint FaceDetailEvery = 5;
        private const int PlainFace = 0;
        private const int SecondPlainFace = 2;

        private readonly TileSpriteDef _def;
        private readonly SpriteCatalog _sprites;
        private readonly Dictionary<string, KindArt> _kinds = new Dictionary<string, KindArt>(StringComparer.Ordinal);
        private SpriteRef[] _outside = Array.Empty<SpriteRef>();
        private string _district = "";

        public TileSet(TileSpriteDef def, SpriteCatalog sprites)
        {
            _def = def;
            _sprites = sprites;
        }

        /// <summary>Stellt Viertel (gezählt ab 1 wie in den Leveldateien) und Umgebung der Karte ein.</summary>
        public void Use(LevelDef level)
        {
            _outside = Row("tiles/void/" + level.Surroundings.ToString().ToLowerInvariant() + "_", "");
            string district = _def.Districts[level.DistrictNumber - 1];
            if (district != _district)
            {
                _district = district;
                _kinds.Clear();
            }
        }

        /// <summary>Bodenbild oder die Fläche außerhalb der Gebäude.</summary>
        public SpriteRef Ground(TileDef tile, int x, int y)
        {
            KindArt art = Of(tile);
            uint mixed = Mix(x, y);
            uint every = art.IsThemed ? ThemedDetailEvery : CommonDetailEvery;
            uint count = (uint)art.Ground.Length;
            if (count == 0)
            {
                return _outside[mixed % (uint)_outside.Length];
            }

            bool hasDetail = count > PlainGrounds && mixed % every == 0;
            uint index = hasDetail ? PlainGrounds + mixed / every % (count - PlainGrounds) : mixed / 6 % PlainGrounds;
            return art.Ground[index % count];
        }

        /// <summary>Dachkante einer Wand; die Nachbarn bestimmen, welche Ränder sie zeigt.</summary>
        public SpriteRef Crown(TileMap map, TileDef tile, int x, int y)
        {
            int mask = (map.At(x, y - 1).IsTall ? _def.NorthBit : 0) + (map.At(x + 1, y).IsTall ? _def.EastBit : 0)
                + (map.At(x, y + 1).IsTall ? _def.SouthBit : 0) + (map.At(x - 1, y).IsTall ? _def.WestBit : 0);
            KindArt art = Of(tile);
            return art.Crowns[BlockColor(x, y, art.Crowns.Length)][mask];
        }

        /// <summary>Sichtbare Vorderseite einer Wand.</summary>
        public SpriteRef Face(TileDef tile, int x, int y)
        {
            KindArt art = Of(tile);
            SpriteRef[] row = art.Faces[BlockColor(x, y, art.Faces.Length)];
            uint mixed = Mix(x, 7919 + y);
            uint index = mixed % FaceDetailEvery == 0
                ? mixed / FaceDetailEvery % (uint)row.Length
                : (uint)(mixed / FaceDetailEvery % 3 == 1 ? SecondPlainFace : PlainFace);
            return row[index % (uint)row.Length];
        }

        // Ganze Häuserblöcke teilen eine Farbe; eine Farbe je Kachel wäre ein Flickenteppich.
        private static int BlockColor(int x, int y, int count)
        {
            return count <= 1 ? 0 : (int)(Mix(x / 13 + 3, y / 11 + 11) % (uint)count);
        }

        // Fester Mischwert der Vorlage aus dem Ort; die Faktoren sind nur große ungerade Zahlen.
        internal static uint Mix(int x, int y)
        {
            unchecked
            {
                uint mixed = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                mixed ^= mixed >> 13;
                mixed *= 0x5BD1E995;
                return mixed ^ (mixed >> 15);
            }
        }

        private KindArt Of(TileDef tile)
        {
            if (!_kinds.TryGetValue(tile.Id, out KindArt art))
            {
                art = tile.IsTall ? WallArt(tile.Id) : GroundArt(tile.Id);
                _kinds.Add(tile.Id, art);
            }

            return art;
        }

        private KindArt GroundArt(string kind)
        {
            SpriteRef[] own = Row("tiles/" + _district + "/" + kind + "_", "");
            return own.Length > 0
                ? new KindArt { Ground = own, IsThemed = true }
                : new KindArt { Ground = kind == "void" ? Array.Empty<SpriteRef>() : Row("tiles/common/" + kind + "_", "") };
        }

        // Nur die gewöhnliche Wand sieht in jedem Viertel anders aus und trägt Farben.
        private KindArt WallArt(string kind)
        {
            bool isThemed = kind == "wall";
            string start = "tiles/" + (isThemed ? _district : "common") + "/" + kind;
            var crowns = new List<SpriteRef[]>();
            var faces = new List<SpriteRef[]>();
            for (int color = 0; color < MaxVariants; color++)
            {
                string end = isThemed ? "_c" + color : "";
                if (!_sprites.TryFind(start + "_top_00" + end, out _))
                {
                    break;
                }

                var row = new SpriteRef[CrownMasks];
                for (int mask = 0; mask < CrownMasks; mask++)
                {
                    row[mask] = _sprites.Find(start + "_top_" + mask.ToString("00") + end);
                }

                crowns.Add(row);
                SpriteRef[] colored = Row(start + "_face_", end);
                faces.Add(colored.Length > 0 ? colored : Row(start + "_face_", ""));
                if (!isThemed)
                {
                    break;
                }
            }

            return new KindArt { Crowns = crowns.ToArray(), Faces = faces.ToArray() };
        }

        private SpriteRef[] Row(string start, string end)
        {
            var found = new List<SpriteRef>();
            for (int i = 0; i < MaxVariants && _sprites.TryFind(start + i + end, out SpriteRef sprite); i++)
            {
                found.Add(sprite);
            }

            return found.ToArray();
        }

        /// <summary>Hält die Bilder einer Kachelart im eingestellten Viertel; Wände je Farbe eine Reihe.</summary>
        private sealed class KindArt
        {
            public SpriteRef[] Ground;
            public bool IsThemed;
            public SpriteRef[][] Crowns;
            public SpriteRef[][] Faces;
        }
    }
}
