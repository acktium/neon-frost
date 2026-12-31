using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Setzt ein Dach aus wenigen gedehnten Bildern zusammen: Deckung in der wirklichen Form des Hauses, Walmflächen je Flügel,
    /// Kanten mit Schnee, darauf Oberlichter, Lüfter und Aufbauten. Was wo steht, folgt allein aus der Karte.
    /// </summary>
    internal sealed class RoofBuilder
    {
        private const string Folder = "tiles/roof/";
        private static readonly IReadOnlyList<string> Things = new[] { "skylight", "vent", "unit" };

        // Höchstens eines davon je Flügel; nur der Dachaufbau nimmt die Farbe des Hauses an.
        private static readonly IReadOnlyList<string> Motifs = new[] { "house", "terrace", "solar", "chimneys" };

        // Lämpchen auf der Terrasse sollen das Auge nicht vom Kampf wegziehen.
        private const float MotifGlow = 0.6f;

        // Knapp vor der Wandkrone derselben Zeile und hinter allem, was vor dem Haus steht.
        private const float InFrontOfWall = 0.01f;
        private const float Step = 0.002f;
        private const float EdgePx = 3f;
        private const float SnowPx = 96f;
        private const float SnowHeightPx = 20f;
        private const int WingTilesForHip = 5;
        private const int WingTilesForHouse = 7;

        private static readonly Rgba Rim = new Rgba(205, 220, 246, 200);
        private static readonly Rgba Shade = new Rgba(8, 10, 22, 220);

        private readonly RoofStates _states;
        private readonly SceneRoofs _tuning;
        private readonly TileSpriteDef _tiles;
        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef _dot;
        private readonly SpriteRef _deck;
        private readonly SpriteRef _hip;
        private readonly SpriteRef _canopy;
        private readonly SpriteRef _awning;
        private readonly SpriteRef[] _snowEdges;
        private readonly SpriteRef[] _things = new SpriteRef[Things.Count];
        private readonly SpriteRef[] _patches = new SpriteRef[Things.Count];
        private readonly SpriteRef[] _motifs = new SpriteRef[Motifs.Count];
        private List<SpriteDraw> _draws;
        private TileMap _map;
        private int _number;
        private int _order;
        private bool _hasSnow;
        private bool _isOpen;
        private Rgba _tone;

        public RoofBuilder(RoofStates states, SceneRoofs tuning, TileSpriteDef tiles, SpriteCatalog sprites)
        {
            _states = states;
            _tuning = tuning;
            _tiles = tiles;
            _sprites = sprites;
            _dot = sprites.Find("fx/spark_2");
            _deck = sprites.Find(Folder + "deck");
            _hip = sprites.Find(Folder + "hip");
            _canopy = sprites.Find(Folder + "canopy");
            _awning = sprites.Find(Folder + "awning");
            _snowEdges = new[] { sprites.Find(Folder + "snow_edge_0"), sprites.Find(Folder + "snow_edge_1") };
        }

        public void Build(FloorState floor, List<Roof> roofs, List<SpriteDraw> draws)
        {
            _draws = draws;
            _map = floor.Map;
            Dress(floor.Season);
            for (int i = 0; i < floor.Level.Buildings.Count; i++)
            {
                LevelBuilding building = floor.Level.Buildings[i];
                if (building.Kind == RoomKind.Arena)
                {
                    continue;
                }

                _number = i;
                _order = 0;
                int first = draws.Count;

                // Häuser in der Halle des Turms bekommen keinen Schnee, kein Grün und kein Laub.
                _isOpen = !floor.IsRoofed(_map.CenterOf(building.OuterTiles[0].X, building.OuterTiles[0].Y));
                _hasSnow = _isOpen && floor.Season == Season.Winter;
                RectF area = AreaOf(building.OuterTiles);

                // Gleiche Hausarten nebeneinander sollen nicht wie ein einziges Dach wirken.
                float shade = TileSet.Mix(building.OuterTiles[0].X, building.OuterTiles[0].Y) % 101u / 100f * _tuning.ToneSpread;
                _tone = Rgba.Lerp(ToRgba(_tuning.ColorOf(building.Kind, 0)), new Rgba(0, 0, 0), shade);
                PaintDeck();
                foreach (TileRect wing in building.OuterTiles)
                {
                    PaintWing(wing, building.Kind);
                }

                PaintEdges(building);
                PaintDoors(floor.Level, building.Kind);
                roofs.Add(new Roof(i, first, draws.Count, area));
            }
        }

        private void Dress(Season season)
        {
            for (int i = 0; i < Things.Count; i++)
            {
                _things[i] = SeasonArt.Find(_sprites, season, Folder + Things[i]);
                _patches[i] = SeasonArt.Find(_sprites, season, Folder + "snow_patch_" + i);
            }

            for (int i = 0; i < Motifs.Count; i++)
            {
                _motifs[i] = SeasonArt.Find(_sprites, season, Folder + Motifs[i]);
            }
        }

        private static Rgba ToRgba(ColorRgb color)
        {
            return new Rgba(color.R, color.G, color.B);
        }

        private RectF AreaOf(IReadOnlyList<TileRect> wings)
        {
            float left = float.MaxValue;
            float top = float.MaxValue;
            float right = 0f;
            float bottom = 0f;
            foreach (TileRect wing in wings)
            {
                left = MathF.Min(left, wing.X * _map.TileSize);
                top = MathF.Min(top, wing.Y * _map.TileSize + _tiles.WallTopOffsetY);
                right = MathF.Max(right, (wing.X + wing.Width) * _map.TileSize);
                bottom = MathF.Max(bottom, (wing.Y + wing.Height) * _map.TileSize);
            }

            return new RectF(left, top, right - left, bottom - top);
        }

        private bool IsRoof(int x, int y)
        {
            return _states.HouseAt(x, y) == _number;
        }

        // Unterkante des Hauses in dieser Spalte: Bis dorthin deckt das Dach, wer weiter unten steht, steht davor.
        private float FrontOf(int x, int y)
        {
            while (IsRoof(x, y + 1))
            {
                y++;
            }

            return (y + 1) * _map.TileSize;
        }

        private void Add(SpriteRef sprite, Vec2 at, Vec2 size, float front, Rgba color, float glow = 1f)
        {
            _order++;
            _draws.Add(new SpriteDraw(sprite, at + new Vec2(0f, _tiles.WallTopOffsetY), size, SpriteLayer.Standing)
            {
                SortY = front + InFrontOfWall + _order * Step, Color = color, Glow = glow
            });
        }

        // Je Kachelzeile ein Streifen, damit L-Formen und abgeschrägte Ecken frei bleiben.
        private void PaintDeck()
        {
            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    if (!IsRoof(x, y))
                    {
                        continue;
                    }

                    float front = FrontOf(x, y);
                    int end = x + 1;
                    while (IsRoof(end, y) && FrontOf(end, y) == front)
                    {
                        end++;
                    }

                    RectF tile = _map.RectOf(x, y);
                    Add(_deck, new Vec2(tile.X, tile.Y), new Vec2((end - x) * tile.Width, tile.Height), front, _tone);
                    x = end - 1;
                }
            }
        }

        private void PaintWing(TileRect wing, RoomKind kind)
        {
            float side = _map.TileSize;
            bool hasCut = !IsRoof(wing.X, wing.Y) || !IsRoof(wing.X + wing.Width - 1, wing.Y)
                || !IsRoof(wing.X, wing.Y + wing.Height - 1) || !IsRoof(wing.X + wing.Width - 1, wing.Y + wing.Height - 1);
            var middle = new Vec2((wing.X + wing.Width * 0.5f) * side, (wing.Y + wing.Height * 0.5f) * side);
            var size = new Vec2(wing.Width * side, wing.Height * side);
            size -= hasCut ? new Vec2(side * 2f, side * 2f) : Vec2.Zero;
            float front = (wing.Y + wing.Height) * side;
            if (wing.Width >= WingTilesForHip && wing.Height >= WingTilesForHip)
            {
                Add(_hip, middle, size, front, Rgba.White);
            }

            uint mixed = TileSet.Mix(wing.X + 5, wing.Y + 3);
            bool hasHouse = wing.Width >= WingTilesForHouse && wing.Height >= WingTilesForHouse && mixed % 3 != 0;
            if (hasHouse)
            {
                uint motif = mixed / 7 % (uint)Motifs.Count;
                Rgba color = motif == 0 ? Rgba.Lerp(_tone, Rgba.White, 0.2f) : Rgba.White;
                Add(_motifs[motif], middle, _sprites.SizeOf(_motifs[motif]), front, color, motif == 0 ? 1f : MotifGlow);
            }

            PaintThings(wing, front, mixed, hasHouse);
        }

        // Jeder Gegenstand hat sein eigenes Viertel des Flügels; so überdecken sie sich nicht.
        private void PaintThings(TileRect wing, float front, uint mixed, bool hasHouse)
        {
            float side = _map.TileSize;
            for (int quarter = 0; quarter < 4; quarter++)
            {
                uint roll = TileSet.Mix(wing.X + quarter * 7, wing.Y + 13);
                bool isPatch = (quarter + mixed) % 2 == 0;
                if (isPatch && !_isOpen)
                {
                    continue;
                }

                SpriteRef sprite = isPatch ? _patches[roll % 3] : _things[(mixed / 4 + (uint)quarter) % 3];
                float reach = hasHouse ? 0.33f : 0.24f;
                float shiftX = (roll >> 6 & 31u) / 31f * 16f - 8f;
                float shiftY = (roll >> 12 & 31u) / 31f * 16f - 8f;
                var at = new Vec2((wing.X + wing.Width * (0.5f + (quarter % 2 == 0 ? -reach : reach))) * side + shiftX,
                    (wing.Y + wing.Height * (0.5f + (quarter < 2 ? -reach : reach))) * side + shiftY);
                Add(sprite, at, _sprites.SizeOf(sprite), front, Rgba.White, 0.6f);
            }
        }

        private void PaintEdges(LevelBuilding building)
        {
            for (int side = 0; side < EdgeSet.Sides; side++)
            {
                bool isLevel = side % 2 == 0;
                int lines = isLevel ? _map.Height : _map.Width;
                int length = isLevel ? _map.Width : _map.Height;
                for (int line = 0; line < lines; line++)
                {
                    for (int from = 0; from < length; from++)
                    {
                        int end = from;
                        while (end < length && IsEdge(side, isLevel ? end : line, isLevel ? line : end))
                        {
                            end++;
                        }

                        if (end > from)
                        {
                            PaintEdge(side, line, from, end, building.Kind);
                            from = end;
                        }
                    }
                }
            }
        }

        private bool IsEdge(int side, int x, int y)
        {
            return IsRoof(x, y) && !IsRoof(x + EdgeSet.StepX(side), y + EdgeSet.StepY(side));
        }

        private void PaintEdge(int side, int line, int from, int end, RoomKind kind)
        {
            float tile = _map.TileSize;
            float start = from * tile;
            float length = (end - from) * tile;
            bool isLevel = side % 2 == 0;
            float front = isLevel ? FrontOf(from, line) : FrontOf(line, end - 1);
            float across = (line + (side == 1 || side == 2 ? 1 : 0)) * tile + (side == 1 || side == 2 ? -EdgePx : EdgePx) * 0.5f;
            Vec2 at = isLevel ? new Vec2(start + length * 0.5f, across) : new Vec2(across, start + length * 0.5f);
            Vec2 size = isLevel ? new Vec2(length, EdgePx) : new Vec2(EdgePx, length);
            if (side == 0 && _hasSnow)
            {
                int pieces = Math.Max(1, (int)MathF.Round(length / SnowPx));
                float width = length / pieces;
                for (int i = 0; i < pieces; i++)
                {
                    Add(_snowEdges[(i + line) % 2], new Vec2(start + (i + 0.5f) * width, line * tile), new Vec2(width, SnowHeightPx), front,
                        Rgba.White);
                }
            }

            if (side == 2 && (kind == RoomKind.Shop || kind == RoomKind.Bar))
            {
                Rgba cloth = ToRgba(_tuning.ColorOf(kind, 1));
                for (int i = from; i < end; i++)
                {
                    Vec2 awning = _sprites.SizeOf(_awning);
                    Add(_awning, new Vec2(i * tile, (line + 1) * tile - awning.Y), new Vec2(tile, awning.Y), front, cloth);
                }
            }

            Add(_dot, at, size, front, side == 0 || side == 3 ? Rim : Shade);
        }

        private void PaintDoors(LevelDef level, RoomKind kind)
        {
            Rgba color = ToRgba(_tuning.ColorOf(kind, 1));
            for (int i = 0; i < level.Doors.Count; i++)
            {
                LevelDoor door = level.Doors[i];
                if (door.IsOuterDoor && IsRoof(door.TileX, door.TileY))
                {
                    // Das Vordach sitzt an der Kante, zu der die Tür hinausgeht.
                    var outward = new Vec2(door.OutsideTileX - door.TileX, door.OutsideTileY - door.TileY);
                    Vec2 at = _map.CenterOf(door.TileX, door.TileY) + outward * (_map.TileSize * 0.25f);
                    Add(_canopy, at, _sprites.SizeOf(_canopy), FrontOf(door.TileX, door.TileY), color);
                }
            }
        }

        /// <summary>Beschreibt ein fertiges Dach: welches Haus, welche Bilder, welche Fläche es höchstens berührt.</summary>
        public readonly struct Roof
        {
            public readonly int House;
            public readonly int First;
            public readonly int End;
            public readonly RectF Area;

            public Roof(int house, int first, int end, RectF area)
            {
                House = house;
                First = first;
                End = end;
                Area = area;
            }
        }
    }
}
