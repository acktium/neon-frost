using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Hängt wenige Leuchtschilder an lange, glatte Hauswände, höchstens eines je Haus. Fenster, Türen und die Dinge davor
    /// bleiben frei. Wo eines hängt, folgt allein aus der Karte.
    /// </summary>
    internal sealed class WallSigns
    {
        private const int Texts = 8;

        // Unterkante über dem Wandfuß; das Schild deckt die Wandfläche und ragt nicht auf die Straße.
        private const float AboveFootPx = 3f;
        private const float PropGapPx = 70f;
        private const float MinGapPx = 420f;
        private static readonly Vec2 PoolSize = new Vec2(190f, 74f);

        private static readonly IReadOnlyList<Rgba> Colors = new[]
        {
            new Rgba(255, 120, 200), new Rgba(255, 205, 120), new Rgba(120, 225, 255), new Rgba(255, 110, 100),
            new Rgba(120, 235, 255), new Rgba(255, 190, 90), new Rgba(255, 110, 210), new Rgba(130, 255, 170)
        };

        private readonly SceneSigns _tuning;
        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef[] _signs = new SpriteRef[Texts];
        private readonly SpriteRef _pool;
        private readonly List<Sign> _placed = new List<Sign>();
        private FloorState _floor;

        public WallSigns(SceneSigns tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _sprites = sprites;
            _pool = sprites.Find("fx/light_pool");
            for (int i = 0; i < Texts; i++)
            {
                _signs[i] = sprites.Find("fx/wall_sign_" + i);
            }
        }

        public void Refresh(FloorState floor)
        {
            if (floor == _floor)
            {
                return;
            }

            _floor = floor;
            _placed.Clear();
            TileMap map = floor.Map;
            for (int y = 0; y < map.Height - 1; y++)
            {
                int length = 0;
                for (int x = 0; x < map.Width; x++)
                {
                    length = IsPlainFront(floor, x, y) ? length + 1 : 0;
                    if (length == _tuning.MinWallTiles && _placed.Count < _tuning.MaxCount)
                    {
                        TryPlace(floor, new Vec2((x + 1 - length * 0.5f) * map.TileSize, (y + 1) * map.TileSize));
                    }
                }
            }
        }

        public void Paint(PaintScene scene)
        {
            TileMap map = scene.Floor.Map;
            for (int i = 0; i < _placed.Count; i++)
            {
                Sign sign = _placed[i];

                // Ein Schild fällt mit seiner Wand.
                var wall = new Vec2(sign.Foot.X, sign.Foot.Y - map.TileSize * 0.5f);
                if (!scene.Reach.Contains(sign.Foot) || !map.At(wall).IsTall)
                {
                    continue;
                }

                SpriteRef sprite = _signs[sign.Text];
                Vec2 at = sign.Foot - new Vec2(0f, AboveFootPx);
                scene.Canvas.Add(new SpriteDraw(sprite, at, _sprites.SizeOf(sprite), SpriteLayer.Standing)
                {
                    SortY = sign.Foot.Y + 0.6f, Glow = _tuning.Glow
                });
                scene.Canvas.Add(new SpriteDraw(_pool, sign.Foot + new Vec2(0f, PoolSize.Y * 0.4f), PoolSize, SpriteLayer.Decal)
                {
                    Color = Colors[sign.Text].Faded(_tuning.PoolStrength)
                });
            }
        }

        private static bool IsPlainFront(FloorState floor, int x, int y)
        {
            TileMap map = floor.Map;
            return !map.IsBorder(x, y) && map.At(x, y).Id == "wall" && !map.At(x, y + 1).IsSolid
                && floor.RoomAt(map.CenterOf(x, y + 1)) == null;
        }

        private void TryPlace(FloorState floor, Vec2 foot)
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                if (Vec2.DistanceSquared(_placed[i].Foot, foot) < MinGapPx * MinGapPx)
                {
                    return;
                }
            }

            for (int i = 0; i < floor.Props.Count; i++)
            {
                if (Vec2.DistanceSquared(floor.Props[i].Pos, foot) < PropGapPx * PropGapPx)
                {
                    return;
                }
            }

            int text = (int)((TileSet.Mix((int)foot.X, (int)foot.Y) % Texts + (uint)_placed.Count) % Texts);
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].Text == text)
                {
                    text = (text + 1) % Texts;
                    i = -1;
                }
            }

            _placed.Add(new Sign { Foot = foot, Text = text });
        }

        /// <summary>Merkt sich ein Schild: Mitte seines Wandfußes und welcher Text.</summary>
        private struct Sign
        {
            public Vec2 Foot;
            public int Text;
        }
    }
}
