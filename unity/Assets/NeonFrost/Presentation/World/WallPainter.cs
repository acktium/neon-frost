using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt Wände mit Höhe (W-02): unten die Vorderseite, darüber die nach oben versetzte Krone. Beide sortieren nach der
    /// Unterkante ihrer Kachel; wer davor steht, verdeckt sie, wer dahinter steht, wird verdeckt.
    /// </summary>
    internal sealed class WallPainter
    {
        private readonly TileSpriteDef _def;
        private readonly TileSet _tiles;

        public WallPainter(TileSpriteDef def, TileSet tiles)
        {
            _def = def;
            _tiles = tiles;
        }

        public void Paint(FloorState floor, TileRows standing)
        {
            TileMap map = floor.Map;
            standing.Begin(map.Height);
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    TileDef tile = map.At(x, y);
                    if (tile.IsTall)
                    {
                        PaintWall(map, tile, x, y, standing);
                    }
                }

                standing.EndRow(y);
            }
        }

        private void PaintWall(TileMap map, TileDef tile, int x, int y, TileRows standing)
        {
            RectF rect = map.RectOf(x, y);
            var corner = new Vec2(rect.X, rect.Y);
            if (!map.At(x, y + 1).IsTall)
            {
                standing.Add(y, new SpriteDraw(_tiles.Face(tile, x, y), corner + new Vec2(0f, _def.WallFaceOffsetY),
                    new Vec2(map.TileSize, _def.WallHeightPx), SpriteLayer.Standing) { SortY = rect.Bottom });
            }

            standing.Add(y, new SpriteDraw(_tiles.Crown(map, tile, x, y), corner + new Vec2(0f, _def.WallTopOffsetY),
                new Vec2(map.TileSize, map.TileSize), SpriteLayer.Standing) { SortY = rect.Bottom });
        }
    }
}
