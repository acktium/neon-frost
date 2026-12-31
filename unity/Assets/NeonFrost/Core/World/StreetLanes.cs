using System.Collections.Generic;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Findet die Fahrbahnen einer Karte: lange, gerade Bänder aus Straßenkacheln, quer und längs.</summary>
    internal static class StreetLanes
    {
        private const string Street = "street";

        // Kürzer lohnt keine Durchfahrt; nebeneinander liegende Reihen gehören zusammen, wenn sie sich so weit decken.
        private const int MinRunTiles = 14;
        private const int MinOverlapTiles = 12;
        private const int MinWidthTiles = 2;

        public static void Find(FloorState floor)
        {
            Scan(floor, isHorizontal: true);
            Scan(floor, isHorizontal: false);
        }

        private static void Scan(FloorState floor, bool isHorizontal)
        {
            int lines = isHorizontal ? floor.Map.Height : floor.Map.Width;
            int first = -1;
            int start = 0;
            int end = 0;
            for (int line = 0; line <= lines; line++)
            {
                int from = 0;
                int to = 0;
                bool hasRun = line < lines && TryLongestRun(floor.Map, isHorizontal, line, out from, out to);
                if (first >= 0 && hasRun && System.Math.Min(end, to) - System.Math.Max(start, from) >= MinOverlapTiles)
                {
                    start = System.Math.Max(start, from);
                    end = System.Math.Min(end, to);
                    continue;
                }

                if (first >= 0 && line - first >= MinWidthTiles)
                {
                    Add(floor, isHorizontal, first, line, start, end);
                }

                first = hasRun ? line : -1;
                start = from;
                end = to;
            }
        }

        private static void Add(FloorState floor, bool isHorizontal, int first, int next, int start, int end)
        {
            float tile = floor.Map.TileSize;
            var lane = new StreetLane(isHorizontal, (first + next) * 0.5f * tile, start * tile, end * tile);
            if (!IsRoofed(floor, lane))
            {
                floor.Traffic.LaneList.Add(lane);
            }
        }

        private static bool IsRoofed(FloorState floor, StreetLane lane)
        {
            Math.Vec2 middle = lane.At((lane.Start + lane.End) * 0.5f);
            int x = floor.Map.ToTile(middle.X);
            int y = floor.Map.ToTile(middle.Y);
            foreach (Defs.Levels.TileRect roof in floor.Level.RoofedTiles)
            {
                if (x >= roof.X && y >= roof.Y && x < roof.X + roof.Width && y < roof.Y + roof.Height)
                {
                    return true;
                }
            }

            return false;
        }

        // Längstes Stück Straße einer Reihe oder Spalte; to zeigt hinter die letzte Kachel.
        private static bool TryLongestRun(TileMap map, bool isHorizontal, int line, out int from, out int to)
        {
            int length = isHorizontal ? map.Width : map.Height;
            int start = -1;
            from = 0;
            to = 0;
            for (int i = 0; i <= length; i++)
            {
                bool isStreet = i < length && (isHorizontal ? map.At(i, line) : map.At(line, i)).Id == Street;
                if (isStreet)
                {
                    start = start < 0 ? i : start;
                    continue;
                }

                if (start >= 0 && i - start > to - from)
                {
                    from = start;
                    to = i;
                }

                start = -1;
            }

            return to - from >= MinRunTiles;
        }
    }
}
