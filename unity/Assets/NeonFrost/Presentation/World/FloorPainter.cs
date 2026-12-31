using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt den Boden: Kacheln des Viertels, Bordsteine und Schneekanten, Türschwellen, Raumeinfassungen und die weichen
    /// Schatten an Wandfüßen, die den Räumen Tiefe geben.
    /// </summary>
    internal sealed class FloorPainter
    {
        private const string Overlay = "tiles/overlay/";
        private const string Snow = "snow";

        private readonly TileSet _tiles;
        private readonly EdgeSet _wallBase;
        private readonly EdgeSet _threshold;
        private readonly EdgeSet _curb;
        private readonly EdgeSet _sidewalk;
        private readonly EdgeSet _snow;
        private readonly EdgeSet _ice;
        private readonly EdgeSet _slick;
        private readonly EdgeSet _shade;
        private readonly SpriteRef _shadeCorner;
        private readonly SpriteRef _sill;
        private readonly EdgeSet[] _inlays;
        private readonly Rgba _snowTint;
        private bool _isMild;

        public FloorPainter(TileSet tiles, SpriteCatalog sprites, float snowTone)
        {
            var tone = (byte)(snowTone * 255f);
            _snowTint = new Rgba(tone, tone, (byte)System.Math.Min(255, tone + 10));
            _tiles = tiles;
            _wallBase = new EdgeSet(sprites, Overlay + "wall_base_");
            _threshold = new EdgeSet(sprites, Overlay + "threshold_");
            _curb = new EdgeSet(sprites, Overlay + "street_curb_");
            _sidewalk = new EdgeSet(sprites, Overlay + "sidewalk_edge_");
            _snow = new EdgeSet(sprites, Overlay + "snow_edge_");
            _ice = new EdgeSet(sprites, Overlay + "ice_edge_");
            _slick = new EdgeSet(sprites, "season/mild/" + Overlay + "ice_edge_");
            _shade = new EdgeSet(sprites, Overlay + "ao_");
            _shadeCorner = sprites.Find(Overlay + "ao_nw");
            _sill = sprites.Find(Overlay + "door_sill");
            _inlays = Inlays(sprites);
        }

        public void Paint(FloorState floor, TileRows ground, TileRows edges, TileRows shades)
        {
            TileMap map = floor.Map;
            _tiles.Use(floor.Level, floor.Season);
            _isMild = floor.Season != Season.Winter;
            ground.Begin(map.Height);
            edges.Begin(map.Height);
            shades.Begin(map.Height);
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    TileDef tile = map.At(x, y);
                    if (tile.IsTall)
                    {
                        continue;
                    }

                    SpriteDraw floorTile = Draw(_tiles.Ground(tile, x, y), map, x, y);
                    ground.Add(y, tile.Id == Snow ? Snowy(floorTile) : floorTile);
                    if (!tile.IsSolid)
                    {
                        PaintEdges(floor, tile, x, y, edges);
                        PaintShades(map, x, y, shades);
                    }
                }

                ground.EndRow(y);
                edges.EndRow(y);
                shades.EndRow(y);
            }
        }

        private static EdgeSet[] Inlays(SpriteCatalog sprites)
        {
            var kinds = (RoomKind[])System.Enum.GetValues(typeof(RoomKind));
            var sets = new EdgeSet[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                // Nicht jede Raumart hat eine eigene Einfassung.
                string start = Overlay + "inlay_" + kinds[i].ToString().ToLowerInvariant() + "_";
                sets[(int)kinds[i]] = sprites.TryFind(start + "n", out _) ? new EdgeSet(sprites, start) : null;
            }

            return sets;
        }

        private static SpriteDraw Draw(SpriteRef sprite, TileMap map, int x, int y)
        {
            RectF rect = map.RectOf(x, y);
            return new SpriteDraw(sprite, new Vec2(rect.X, rect.Y), new Vec2(rect.Width, rect.Height), SpriteLayer.Floor);
        }

        private void PaintEdges(FloorState floor, TileDef tile, int x, int y, TileRows edges)
        {
            TileMap map = floor.Map;
            if (tile.Id == "door_open")
            {
                edges.Add(y, Draw(_sill, map, x, y));
                return;
            }

            for (int side = 0; side < EdgeSet.Sides; side++)
            {
                TileDef neighbor = map.At(x + EdgeSet.StepX(side), y + EdgeSet.StepY(side));
                bool isDrifted = !neighbor.IsTall && (tile.Id == Snow || neighbor.Id == Snow) && _tiles.SnowAt(x, y) != null;
                EdgeSet set = isDrifted ? null : EdgeOf(tile, neighbor);
                if (set != null)
                {
                    edges.Add(y, Draw(set.Side(side), map, x, y));
                }
            }

            PaintDrifts(tile, map, x, y, edges);
            LevelRoom room = floor.RoomAt(map.CenterOf(x, y));
            EdgeSet inlay = room == null ? null : _inlays[(int)room.Kind];
            if (inlay == null)
            {
                return;
            }

            TileRect tiles = room.Tiles;
            AddIf(y == tiles.Y, inlay, 0, map, x, y, edges);
            AddIf(x == tiles.X + tiles.Width - 1, inlay, 1, map, x, y, edges);
            AddIf(y == tiles.Y + tiles.Height - 1, inlay, 2, map, x, y, edges);
            AddIf(x == tiles.X, inlay, 3, map, x, y, edges);
        }

        // Schnee der Nachbarn weht herein. Grenzt er nur mit der Ecke an, rundet ein Zipfel sie ab.
        private void PaintDrifts(TileDef tile, TileMap map, int x, int y, TileRows edges)
        {
            SnowEdges snow = _tiles.SnowAt(x, y);
            if (snow == null || tile.Id == Snow)
            {
                return;
            }

            for (int side = 0; side < EdgeSet.Sides; side++)
            {
                int next = (side + 1) % EdgeSet.Sides;
                int stepX = EdgeSet.StepX(side);
                int stepY = EdgeSet.StepY(side);
                bool isBeside = map.At(x + stepX, y + stepY).Id == Snow;
                bool isNextBeside = map.At(x + EdgeSet.StepX(next), y + EdgeSet.StepY(next)).Id == Snow;
                if (isBeside)
                {
                    edges.Add(y, Snowy(Draw(snow.Side(side, x, y), map, x, y)));
                }

                if (!isBeside && !isNextBeside && map.At(x + stepX + EdgeSet.StepX(next), y + stepY + EdgeSet.StepY(next)).Id == Snow)
                {
                    edges.Add(y, Snowy(Draw(snow.Corner(side), map, x, y)));
                }
            }
        }

        private SpriteDraw Snowy(SpriteDraw draw)
        {
            // Nur Schnee blendet; Wiese und Laub sind schon dunkel genug.
            draw.Color = _isMild ? Rgba.White : _snowTint;
            return draw;
        }

        private static void AddIf(bool isEdge, EdgeSet set, int side, TileMap map, int x, int y, TileRows edges)
        {
            if (isEdge)
            {
                edges.Add(y, Draw(set.Side(side), map, x, y));
            }
        }

        // Welche Kante eine Kachel zu ihrem Nachbarn zeigt; null: keine.
        private EdgeSet EdgeOf(TileDef tile, TileDef neighbor)
        {
            if (neighbor.IsTall)
            {
                return neighbor.Id == "door" || neighbor.Id == "door_locked" ? _threshold : _wallBase;
            }

            switch (tile.Id)
            {
                case "street":
                    return neighbor.Id == "sidewalk" || neighbor.Id == Snow ? _curb : null;
                case "sidewalk":
                    return neighbor.Id == "street" ? _sidewalk : null;
                case Snow:
                    return neighbor.Id == "street" ? _sidewalk : neighbor.Id == "sidewalk" ? _snow : null;
                case "ice":
                    return neighbor.Id != "ice" ? _isMild ? _slick : _ice : null;
                default:
                    return null;
            }
        }

        private void PaintShades(TileMap map, int x, int y, TileRows shades)
        {
            bool isNorthTall = map.At(x, y - 1).IsTall;
            for (int side = 0; side < EdgeSet.Sides; side++)
            {
                if (map.At(x + EdgeSet.StepX(side), y + EdgeSet.StepY(side)).IsTall)
                {
                    shades.Add(y, Draw(_shade.Side(side), map, x, y));
                }
            }

            if (!isNorthTall && !map.At(x - 1, y).IsTall && map.At(x - 1, y - 1).IsTall)
            {
                shades.Add(y, Draw(_shadeCorner, map, x, y));
            }
        }
    }

    /// <summary>Hält ein Kantenbild je Himmelsrichtung: 0 Norden, 1 Osten, 2 Süden, 3 Westen.</summary>
    internal sealed class EdgeSet
    {
        public const int Sides = 4;
        private const string Letters = "nesw";

        private readonly SpriteRef[] _sides = new SpriteRef[Sides];

        public EdgeSet(SpriteCatalog sprites, string start)
        {
            for (int i = 0; i < Sides; i++)
            {
                _sides[i] = sprites.Find(start + Letters[i]);
            }
        }

        public static int StepX(int side)
        {
            return side == 1 ? 1 : side == 3 ? -1 : 0;
        }

        public static int StepY(int side)
        {
            return side == 0 ? -1 : side == 2 ? 1 : 0;
        }

        public SpriteRef Side(int side)
        {
            return _sides[side];
        }
    }
}
