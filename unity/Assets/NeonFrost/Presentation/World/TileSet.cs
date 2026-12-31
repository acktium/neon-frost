using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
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
        private readonly int _forecourtDistrict;
        private readonly Dictionary<string, DistrictArt> _districts = new Dictionary<string, DistrictArt>(StringComparer.Ordinal);
        private SpriteRef[] _outside = Array.Empty<SpriteRef>();
        private LevelDef _level;
        private Season _season;
        private DistrictArt _own;
        private DistrictArt _forecourt;

        /// <param name="forecourtDistrict">Viertel des Vorplatzes, gezählt ab 1; siehe tuning/scene.json.</param>
        public TileSet(TileSpriteDef def, SpriteCatalog sprites, int forecourtDistrict)
        {
            _def = def;
            _sprites = sprites;
            _forecourtDistrict = forecourtDistrict;
        }

        /// <summary>Stellt Viertel (gezählt ab 1 wie in den Leveldateien), Umgebung der Karte und Jahreszeit ein.</summary>
        public void Use(LevelDef level, Season season)
        {
            if (season != _season)
            {
                _season = season;
                _districts.Clear();
            }

            _outside = Row("tiles/void/" + level.Surroundings.ToString().ToLowerInvariant() + "_", "");
            _level = level;
            _own = ArtOf(level.DistrictNumber);
            _forecourt = ArtOf(_forecourtDistrict);
        }

        /// <summary>Überwehte Ränder für Schnee auf dieser Kachel; null, wo er harte Kanten behält.</summary>
        public SnowEdges SnowAt(int x, int y)
        {
            return DistrictAt(x, y).Snow;
        }

        /// <summary>Bodenbild oder die Fläche außerhalb der Gebäude.</summary>
        public SpriteRef Ground(TileDef tile, int x, int y)
        {
            KindArt art = Of(tile, x, y);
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
            KindArt art = Of(tile, x, y);
            return art.Crowns[BlockColor(x, y, art.Crowns.Length)][mask];
        }

        /// <summary>Sichtbare Vorderseite einer Wand.</summary>
        public SpriteRef Face(TileDef tile, int x, int y)
        {
            KindArt art = Of(tile, x, y);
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

        // Ist die Karte zum Teil überdacht, trägt ihr freier Teil die Kacheln der Stadt draußen und nicht die der Halle.
        private DistrictArt DistrictAt(int x, int y)
        {
            if (!_level.IsOutdoor || _level.RoofedTiles.Count == 0)
            {
                return _own;
            }

            for (int i = 0; i < _level.RoofedTiles.Count; i++)
            {
                TileRect roof = _level.RoofedTiles[i];
                if (x >= roof.X && y >= roof.Y && x < roof.X + roof.Width && y < roof.Y + roof.Height)
                {
                    return _own;
                }
            }

            return _forecourt;
        }

        private DistrictArt ArtOf(int number)
        {
            string name = _def.Districts[number - 1];
            if (!_districts.TryGetValue(name, out DistrictArt art))
            {
                bool hasOwnSnow = _season == Season.Winter && _sprites.TryFind("tiles/" + name + "/snow_0", out _);
                art = new DistrictArt
                {
                    Name = name, Snow = SnowEdges.FindOrNull(_sprites, _season, "tiles/" + (hasOwnSnow ? name : "common") + "/")
                };
                _districts.Add(name, art);
            }

            return art;
        }

        private KindArt Of(TileDef tile, int x, int y)
        {
            DistrictArt district = DistrictAt(x, y);
            if (!district.Kinds.TryGetValue(tile.Id, out KindArt art))
            {
                art = tile.IsTall ? WallArt(tile.Id, district.Name) : GroundArt(tile.Id, district.Name);
                district.Kinds.Add(tile.Id, art);
            }

            return art;
        }

        private KindArt GroundArt(string kind, string district)
        {
            // Was im Winter Schnee oder Eis ist, sieht sonst in jedem Viertel gleich aus.
            bool isSeasonal = _season != Season.Winter && (kind == "snow" || kind == "ice");
            SpriteRef[] own = isSeasonal ? Array.Empty<SpriteRef>() : Row("tiles/" + district + "/" + kind + "_", "");
            return own.Length > 0
                ? new KindArt { Ground = own, IsThemed = true }
                : new KindArt { Ground = kind == "void" ? Array.Empty<SpriteRef>() : Row("tiles/common/" + kind + "_", "") };
        }

        // Nur die gewöhnliche Wand sieht in jedem Viertel anders aus und trägt Farben.
        private KindArt WallArt(string kind, string district)
        {
            bool isThemed = kind == "wall";
            string start = "tiles/" + (isThemed ? district : "common") + "/" + kind;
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
                    row[mask] = SeasonArt.Find(_sprites, _season, start + "_top_" + mask.ToString("00") + end);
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
            for (int i = 0; i < MaxVariants && SeasonArt.TryFind(_sprites, _season, start + i + end, out SpriteRef sprite); i++)
            {
                found.Add(sprite);
            }

            return found.ToArray();
        }

        /// <summary>Hält alles, was von einem Viertel schon gesucht ist.</summary>
        private sealed class DistrictArt
        {
            public readonly Dictionary<string, KindArt> Kinds = new Dictionary<string, KindArt>(StringComparer.Ordinal);
            public string Name;
            public SnowEdges Snow;
        }

        /// <summary>Hält die Bilder einer Kachelart in einem Viertel; Wände je Farbe eine Reihe.</summary>
        private sealed class KindArt
        {
            public SpriteRef[] Ground;
            public bool IsThemed;
            public SpriteRef[][] Crowns;
            public SpriteRef[][] Faces;
        }
    }
}
