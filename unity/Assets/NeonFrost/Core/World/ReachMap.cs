using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Flutfüllung einer Karte im Abstand von vier Pixeln: wohin ein Körper mit festem Radius von einem Ort aus kommt, ohne
    /// etwas zu zerstören. Für die Prüfung der Karten, nicht fürs laufende Spiel.
    /// </summary>
    internal sealed class ReachMap
    {
        // Feinheit des Rasters: klein genug, um schmale Durchgänge nicht zu übersehen.
        public const int StepPx = 4;

        // Abstand der Proben auf einer Strecke, kleiner als das Raster.
        private const float LineStepPx = 3f;
        private const byte Blocked = 0;
        private const byte Free = 1;
        private const byte Reached = 2;

        private readonly FloorState floor;
        private readonly bool canOpenLocked;
        private readonly float radius;
        private readonly int width;
        private readonly int height;
        private readonly byte[] cells;

        public ReachMap(FloorState floor, float radius, bool canOpenLocked)
        {
            this.floor = floor;
            this.radius = radius;
            this.canOpenLocked = canOpenLocked;
            width = floor.Map.Width * floor.Map.TileSize / StepPx + 1;
            height = floor.Map.Height * floor.Map.TileSize / StepPx + 1;
            cells = new byte[width * height];
            Array.Fill(cells, Free);
            StampObstacles();
        }

        /// <summary>Füllt von einem Ort aus; falsch, wenn der Körper dort gar nicht stehen kann.</summary>
        public bool FloodFrom(Vec2 start)
        {
            int first = IndexAt(start);
            if (first < 0 || cells[first] == Blocked)
            {
                return false;
            }

            var open = new Stack<int>();
            Visit(first, open);
            while (open.Count > 0)
            {
                int cell = open.Pop();
                int x = cell % width;
                int y = cell / width;
                if (x + 1 < width)
                {
                    Visit(cell + 1, open);
                }

                if (x > 0)
                {
                    Visit(cell - 1, open);
                }

                if (y + 1 < height)
                {
                    Visit(cell + width, open);
                }

                if (y > 0)
                {
                    Visit(cell - width, open);
                }
            }

            return true;
        }

        /// <summary>Kommt der Körper genau hierher?</summary>
        public bool Contains(Vec2 pos)
        {
            int cell = IndexAt(pos);
            return cell >= 0 && cells[cell] == Reached;
        }

        /// <summary>
        /// Kommt der Körper so nah an ein Rechteck, dass er es bedienen kann, ohne Wand oder Fenster dazwischen?
        /// </summary>
        public bool Touches(RectF target, float reachPx)
        {
            int bottom = System.Math.Min(height - 1, (int)((target.Bottom + reachPx) / StepPx));
            int right = System.Math.Min(width - 1, (int)((target.Right + reachPx) / StepPx));
            for (int y = System.Math.Max(0, (int)((target.Top - reachPx) / StepPx)); y <= bottom; y++)
            {
                for (int x = System.Math.Max(0, (int)((target.Left - reachPx) / StepPx)); x <= right; x++)
                {
                    var pos = new Vec2(x * StepPx, y * StepPx);
                    Vec2 edge = target.ClosestPoint(pos);
                    if (cells[y * width + x] == Reached && Vec2.Distance(edge, pos) <= reachPx && HasNoWallBetween(pos, edge))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Anteil der freien Stellen eines Rechtecks, an die der Körper kommt; 1, wenn es dort gar keine freie gibt.</summary>
        public float ShareOf(RectF area)
        {
            int free = 0;
            int reached = 0;
            for (int y = (int)MathF.Ceiling(area.Top / StepPx); y * StepPx <= area.Bottom; y++)
            {
                for (int x = (int)MathF.Ceiling(area.Left / StepPx); x * StepPx <= area.Right; x++)
                {
                    byte cell = cells[y * width + x];
                    free += cell == Blocked ? 0 : 1;
                    reached += cell == Reached ? 1 : 0;
                }
            }

            return free == 0 ? 1f : reached / (float)free;
        }

        private void Visit(int cell, Stack<int> open)
        {
            if (cells[cell] == Free)
            {
                cells[cell] = Reached;
                open.Push(cell);
            }
        }

        private int IndexAt(Vec2 pos)
        {
            int x = (int)MathF.Round(pos.X / StepPx);
            int y = (int)MathF.Round(pos.Y / StepPx);
            return x >= 0 && y >= 0 && x < width && y < height ? y * width + x : -1;
        }

        private void StampObstacles()
        {
            TileMap map = floor.Map;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (SweepTest.IsWall(map, x, y, canOpenLocked))
                    {
                        Stamp(map.RectOf(x, y));
                    }
                }
            }

            foreach (Prop prop in floor.PropList)
            {
                if (prop.HasBody && prop.Def.BlocksMovement)
                {
                    Stamp(prop.Body);
                }
            }
        }

        /// <summary>Sperrt zeilenweise alles, was näher als der Radius an diesem Rechteck liegt.</summary>
        private void Stamp(RectF rect)
        {
            float limit = radius - Collision.TolerancePx;
            int bottom = System.Math.Min(height - 1, (int)((rect.Bottom + limit) / StepPx));
            for (int y = System.Math.Max(0, (int)MathF.Ceiling((rect.Top - limit) / StepPx)); y <= bottom; y++)
            {
                float above = MathF.Max(0f, MathF.Max(rect.Top - y * StepPx, y * StepPx - rect.Bottom));
                float side = MathF.Sqrt(MathF.Max(0f, limit * limit - above * above));
                int left = System.Math.Max(0, (int)MathF.Ceiling((rect.Left - side) / StepPx));
                int right = System.Math.Min(width - 1, (int)MathF.Floor((rect.Right + side) / StepPx));
                if (right >= left)
                {
                    Array.Fill(cells, Blocked, y * width + left, right - left + 1);
                }
            }
        }

        private bool HasNoWallBetween(Vec2 from, Vec2 to)
        {
            int count = System.Math.Max(1, (int)(Vec2.Distance(from, to) / LineStepPx));
            for (int i = 0; i <= count; i++)
            {
                Vec2 pos = Vec2.Lerp(from, to, i / (float)count);
                if (SweepTest.IsWall(floor.Map, floor.Map.ToTile(pos.X), floor.Map.ToTile(pos.Y), canOpenLocked))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
