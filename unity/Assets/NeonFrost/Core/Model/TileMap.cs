using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält die Kacheln der Ebene mit ihrem Restleben. Ändern darf sie nur TileService. Jenseits des Randes liegt feste Leere.
    /// </summary>
    public sealed class TileMap
    {
        private const string OutsideKind = "void";

        private readonly TileDef[] tiles;
        private readonly float[] health;
        private readonly TileDef outside;

        internal TileMap(LevelDef level, DefTable<TileDef> kinds)
        {
            Width = level.WidthTiles;
            Height = level.HeightTiles;
            TileSize = level.TileSizePx;
            outside = kinds[OutsideKind];
            tiles = new TileDef[Width * Height];
            health = new float[tiles.Length];
            IReadOnlyList<string> names = level.TileKinds;
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i] = kinds[names[i]];
                health[i] = tiles[i].Health;
            }
        }

        /// <summary>Breite in Kacheln.</summary>
        public int Width { get; }

        /// <summary>Höhe in Kacheln.</summary>
        public int Height { get; }

        /// <summary>Kantenlänge einer Kachel in Pixeln.</summary>
        public int TileSize { get; }

        /// <summary>Wächst mit jeder geänderten Kachel; wer etwas aus der Karte ableitet, vergleicht diese Zahl.</summary>
        public int Version { get; private set; }

        /// <summary>Die ganze Karte in Weltpixeln.</summary>
        public RectF Bounds => new RectF(0f, 0f, Width * TileSize, Height * TileSize);

        public bool Contains(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        /// <summary>Die äußerste Kachelreihe ist unzerstörbar.</summary>
        public bool IsBorder(int x, int y)
        {
            return x <= 0 || y <= 0 || x >= Width - 1 || y >= Height - 1;
        }

        /// <summary>Art der Kachel; außerhalb der Karte ist alles Leere.</summary>
        public TileDef At(int x, int y)
        {
            return Contains(x, y) ? tiles[y * Width + x] : outside;
        }

        /// <summary>Art der Kachel unter einem Ort in Weltpixeln.</summary>
        public TileDef At(Vec2 pos)
        {
            return At(ToTile(pos.X), ToTile(pos.Y));
        }

        public bool IsSolid(int x, int y)
        {
            return At(x, y).IsSolid;
        }

        /// <summary>Restleben der Kachel; 0 bei Unzerstörbarem.</summary>
        public float HealthAt(int x, int y)
        {
            return Contains(x, y) ? health[y * Width + x] : 0f;
        }

        /// <summary>Kachelnummer zu einer Weltkoordinate.</summary>
        public int ToTile(float px)
        {
            return (int)MathF.Floor(px / TileSize);
        }

        public RectF RectOf(int x, int y)
        {
            return new RectF(x * TileSize, y * TileSize, TileSize, TileSize);
        }

        public Vec2 CenterOf(int x, int y)
        {
            return new Vec2((x + 0.5f) * TileSize, (y + 0.5f) * TileSize);
        }

        internal void Replace(int x, int y, TileDef kind)
        {
            int index = IndexOf(x, y);
            tiles[index] = kind;
            health[index] = kind.Health;
            Version++;
        }

        internal void SetHealth(int x, int y, float value)
        {
            health[IndexOf(x, y)] = value;
        }

        private int IndexOf(int x, int y)
        {
            return Contains(x, y)
                ? y * Width + x
                : throw new ArgumentOutOfRangeException(nameof(x), "Die Kachel " + x + ", " + y + " liegt außerhalb der Karte.");
        }
    }
}
