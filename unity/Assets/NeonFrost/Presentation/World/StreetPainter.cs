using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt die Zeichnung der Straße auf die Kacheln: eine Neonbahn um jedes Haus, den Hauptweg mit hellen Strichen und vor
    /// jeder Außentür einen Vorplatz, dessen Farbe sagt, ob sie verriegelt ist.
    /// </summary>
    internal sealed class StreetPainter
    {
        private const string Overlay = "tiles/overlay/";
        private const int Masks = 16;

        // Verbindungen eines geraden Stücks: Norden und Süden, Osten und Westen.
        private const int Upright = 5;
        private const int Level = 10;

        private static readonly Rgba DashColor = new Rgba(255, 244, 220);

        private readonly SceneGround _tuning;
        private readonly SceneDoors _doors;
        private readonly SpriteRef[] _lanes = new SpriteRef[Masks];
        private readonly SpriteRef[] _ways = new SpriteRef[Masks];
        private readonly SpriteRef _dashUpright;
        private readonly SpriteRef _dashLevel;
        private readonly EdgeSet _porches;
        private readonly StreetPlan _plan = new StreetPlan();
        private FloorState _floor;

        public StreetPainter(SceneTuning tuning, SpriteCatalog sprites)
        {
            _tuning = tuning.Ground;
            _doors = tuning.Doors;
            for (int i = 0; i < Masks; i++)
            {
                _lanes[i] = sprites.Find(Overlay + "lane_" + i.ToString("00"));
                _ways[i] = sprites.Find(Overlay + "way_" + i.ToString("00"));
            }

            _dashUpright = sprites.Find(Overlay + "way_dash_v");
            _dashLevel = sprites.Find(Overlay + "way_dash_h");
            _porches = new EdgeSet(sprites, Overlay + "porch_");
        }

        public void Paint(FloorState floor, TileRows street)
        {
            if (floor != _floor)
            {
                _floor = floor;
                _plan.Read(floor);
            }

            TileMap map = floor.Map;
            street.Begin(map.Height);
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (!map.At(x, y).IsSolid)
                    {
                        PaintWay(floor, x, y, street);
                        PaintLane(floor, x, y, street);
                    }
                }

                PaintPorches(floor, y, street);
                street.EndRow(y);
            }
        }

        private void PaintWay(FloorState floor, int x, int y, TileRows street)
        {
            if (!_plan.IsWay(x, y))
            {
                return;
            }

            int mask = _plan.WayMask(x, y);
            street.Add(y, Draw(_ways[mask], floor.Map, x, y, ToRgba(floor.Def.LaneColors[1]).Faded(_tuning.WayAlpha), 0f));
            if (mask == Upright || mask == Level)
            {
                SpriteRef dash = mask == Upright ? _dashUpright : _dashLevel;
                street.Add(y, Draw(dash, floor.Map, x, y, DashColor.Faded(_tuning.WayDashAlpha), 0f));
            }
        }

        private void PaintLane(FloorState floor, int x, int y, TileRows street)
        {
            int house = _plan.LaneAt(x, y);
            if (house != StreetPlan.None)
            {
                Rgba color = ToRgba(floor.Def.LaneColors[(house + 1) % 2]).Faded(_tuning.LaneAlpha);
                street.Add(y, Draw(_lanes[_plan.LaneMask(x, y)], floor.Map, x, y, color, _tuning.LaneGlow));
            }
        }

        private void PaintPorches(FloorState floor, int row, TileRows street)
        {
            for (int i = 0; i < floor.Level.Doors.Count; i++)
            {
                LevelDoor door = floor.Level.Doors[i];
                if (!door.IsOuterDoor || door.OutsideTileY != row)
                {
                    continue;
                }

                for (int side = 0; side < EdgeSet.Sides; side++)
                {
                    if (door.OutsideTileX + EdgeSet.StepX(side) == door.TileX && row + EdgeSet.StepY(side) == door.TileY)
                    {
                        bool isLocked = floor.Map.At(door.TileX, door.TileY).Id == "door_locked";
                        Rgba color = ToRgba(isLocked ? _doors.LockedColor : _doors.ClosedColor).Faded(_tuning.PorchAlpha);
                        street.Add(row, Draw(_porches.Side(side), floor.Map, door.OutsideTileX, row, color, _tuning.PorchGlow));
                    }
                }
            }
        }

        private static Rgba ToRgba(ColorRgb color)
        {
            return new Rgba(color.R, color.G, color.B);
        }

        private static SpriteDraw Draw(SpriteRef sprite, TileMap map, int x, int y, Rgba color, float glow)
        {
            RectF rect = map.RectOf(x, y);
            return new SpriteDraw(sprite, new Vec2(rect.X, rect.Y), new Vec2(rect.Width, rect.Height), SpriteLayer.Floor)
            {
                Color = color, Glow = glow
            };
        }
    }
}
