using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Weiß, wo auf einer Karte Neonbahnen und der Hauptweg liegen: eine Bahn um jedes Haus und ein Weg vom Start über das
    /// Wahrzeichen zum Aufzug, möglichst gerade und auf der Straße. Er folgt allein aus der Karte und ändert sich nie.
    /// </summary>
    internal sealed class StreetPlan
    {
        /// <summary>Kein Haus an dieser Kachel.</summary>
        public const int None = -1;

        // Wegkosten je Kachel: Knicke, Hauswände und Türen meidet der Weg, solange es ohne sie geht.
        private const int StepCost = 2;
        private const int TurnCost = 4;
        private const int LaneCost = 2;
        private const int IndoorCost = 12;
        private const int MaxStep = StepCost + TurnCost + LaneCost + IndoorCost;
        private const int Sides = EdgeSet.Sides;

        private readonly List<int>[] _queue = new List<int>[MaxStep + 1];
        private int _width;
        private int _height;
        private int[] _house = Array.Empty<int>();
        private int[] _lane = Array.Empty<int>();
        private bool[] _way = Array.Empty<bool>();
        private bool[] _open = Array.Empty<bool>();
        private int[] _cost = Array.Empty<int>();
        private int[] _from = Array.Empty<int>();

        public StreetPlan()
        {
            for (int i = 0; i < _queue.Length; i++)
            {
                _queue[i] = new List<int>();
            }
        }

        public void Read(FloorState floor)
        {
            TileMap map = floor.Map;
            _width = map.Width;
            _height = map.Height;
            int count = _width * _height;
            _house = new int[count];
            _lane = new int[count];
            _way = new bool[count];
            _open = new bool[count];
            _cost = new int[count * Sides];
            _from = new int[count * Sides];
            Array.Fill(_house, None);
            Array.Fill(_lane, None);
            MarkHouses(floor.Level);
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    TileDef tile = map.At(x, y);
                    int at = y * _width + x;
                    _open[at] = !tile.IsSolid || tile.Id == "door" || tile.Id == "door_locked";
                    _lane[at] = tile.IsSolid || _house[at] != None ? None : HouseBeside(x, y);
                }
            }

            Vec2 middle = floor.Level.MainLandmark;
            Connect(map, (floor.Level.BigStart + floor.Level.SmallStart) * 0.5f, middle);
            Connect(map, middle, floor.Elevator.Pos);
        }

        /// <summary>Nummer des Hauses, dessen Bahn über diese Kachel läuft, sonst None.</summary>
        public int LaneAt(int x, int y)
        {
            return IsInside(x, y) ? _lane[y * _width + x] : None;
        }

        /// <summary>Seiten, zu denen die Bahn weiterläuft: 1 Norden, 2 Osten, 4 Süden, 8 Westen.</summary>
        public int LaneMask(int x, int y)
        {
            int house = LaneAt(x, y);
            int mask = 0;
            for (int side = 0; side < Sides; side++)
            {
                int nextX = x + EdgeSet.StepX(side);
                int nextY = y + EdgeSet.StepY(side);
                if (house != None && LaneAt(nextX, nextY) == house && ShareWall(house, x, y, nextX, nextY))
                {
                    mask |= 1 << side;
                }
            }

            return mask;
        }

        /// <summary>Wahr: Der Hauptweg läuft im Freien über diese Kachel.</summary>
        public bool IsWay(int x, int y)
        {
            return IsInside(x, y) && _way[y * _width + x];
        }

        /// <summary>Seiten, zu denen der Hauptweg weiterläuft; gezählt wie bei LaneMask.</summary>
        public int WayMask(int x, int y)
        {
            int mask = 0;
            for (int side = 0; side < Sides; side++)
            {
                mask |= IsWay(x + EdgeSet.StepX(side), y + EdgeSet.StepY(side)) ? 1 << side : 0;
            }

            return mask;
        }

        private bool IsInside(int x, int y)
        {
            return x >= 0 && y >= 0 && x < _width && y < _height;
        }

        private void MarkHouses(LevelDef level)
        {
            for (int i = 0; i < level.Buildings.Count; i++)
            {
                // Die Arena ist ein Kampfplatz: Dort liegt nur, was der Boss ansagt.
                if (level.Buildings[i].Kind == RoomKind.Arena)
                {
                    continue;
                }

                foreach (TileRect rect in level.Buildings[i].OuterTiles)
                {
                    for (int y = rect.Y; y < Math.Min(_height, rect.Y + rect.Height); y++)
                    {
                        for (int x = rect.X; x < Math.Min(_width, rect.X + rect.Width); x++)
                        {
                            _house[y * _width + x] = i;
                        }
                    }
                }
            }
        }

        private int HouseAt(int x, int y)
        {
            return IsInside(x, y) ? _house[y * _width + x] : None;
        }

        private int HouseBeside(int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int house = HouseAt(x + dx, y + dy);
                    if (house != None)
                    {
                        return house;
                    }
                }
            }

            return None;
        }

        // Zwei Kacheln gehören nur zusammen, wenn sie derselben Wand folgen; sonst entstünden in engen Gassen Leitern.
        private bool ShareWall(int house, int x, int y, int otherX, int otherY)
        {
            for (int wallY = Math.Max(y, otherY) - 1; wallY <= Math.Min(y, otherY) + 1; wallY++)
            {
                for (int wallX = Math.Max(x, otherX) - 1; wallX <= Math.Min(x, otherX) + 1; wallX++)
                {
                    if (HouseAt(wallX, wallY) == house)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Günstigster Weg über Kachel und Laufrichtung; die Kosten sind klein und ganz, darum genügen reihum genutzte Fächer.
        private void Connect(TileMap map, Vec2 from, Vec2 to)
        {
            int start = NearestOpen(map, from);
            int goal = NearestOpen(map, to);
            if (start == None || goal == None)
            {
                return;
            }

            Array.Fill(_cost, int.MaxValue);
            for (int i = 0; i < _queue.Length; i++)
            {
                _queue[i].Clear();
            }

            for (int side = 0; side < Sides; side++)
            {
                _cost[start * Sides + side] = 0;
                _from[start * Sides + side] = None;
                _queue[0].Add(start * Sides + side);
            }

            int empty = 0;
            for (int cost = 0; empty <= MaxStep; cost++)
            {
                List<int> due = _queue[cost % _queue.Length];
                empty = due.Count == 0 ? empty + 1 : 0;
                for (int i = 0; i < due.Count; i++)
                {
                    int state = due[i];
                    if (_cost[state] != cost)
                    {
                        continue;
                    }

                    if (state / Sides == goal)
                    {
                        Mark(state);
                        return;
                    }

                    Spread(state, cost);
                }

                due.Clear();
            }
        }

        private void Spread(int state, int cost)
        {
            int x = state / Sides % _width;
            int y = state / Sides / _width;
            for (int side = 0; side < Sides; side++)
            {
                int nextX = x + EdgeSet.StepX(side);
                int nextY = y + EdgeSet.StepY(side);
                int next = nextY * _width + nextX;
                if (!IsInside(nextX, nextY) || !_open[next])
                {
                    continue;
                }

                int sum = cost + StepCost + (side == state % Sides ? 0 : TurnCost) + (_house[next] != None ? IndoorCost : 0)
                    + (_lane[next] != None ? LaneCost : 0);
                if (sum < _cost[next * Sides + side])
                {
                    _cost[next * Sides + side] = sum;
                    _from[next * Sides + side] = state;
                    _queue[sum % _queue.Length].Add(next * Sides + side);
                }
            }
        }

        private void Mark(int state)
        {
            for (; state != None; state = _from[state])
            {
                int at = state / Sides;
                _way[at] = _way[at] || _house[at] == None;
            }
        }

        private int NearestOpen(TileMap map, Vec2 pos)
        {
            const int Search = 3;
            int best = None;
            float bestDistance = float.MaxValue;
            for (int y = map.ToTile(pos.Y) - Search; y <= map.ToTile(pos.Y) + Search; y++)
            {
                for (int x = map.ToTile(pos.X) - Search; x <= map.ToTile(pos.X) + Search; x++)
                {
                    float distance = Vec2.DistanceSquared(map.CenterOf(x, y), pos);
                    if (IsInside(x, y) && _open[y * _width + x] && distance < bestDistance)
                    {
                        best = y * _width + x;
                        bestDistance = distance;
                    }
                }
            }

            return best;
        }
    }
}
