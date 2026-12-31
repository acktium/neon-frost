using System;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Zählt, was auf einer Karte ist: Grundlage der Pflichtinhalte und Auskunft für den, der eine Karte baut.</summary>
    public sealed class LevelMeasure
    {
        private const string TreeKind = "xmas_tree";
        private const string SnowmanKind = "snowman";
        private const string PresentKind = "gift";

        internal LevelMeasure(LevelDef level, TileMap map)
        {
            Level = level.Id;
            Shops = CountRooms(level, RoomKind.Shop);
            Homes = CountRooms(level, RoomKind.Home);
            Bars = CountRooms(level, RoomKind.Bar);
            SecretRooms = CountRooms(level, RoomKind.Secret);
            Rooms = level.Rooms.Count;
            Stations = level.Stations.Count;
            Spawns = level.Spawns.Count;
            Pickups = level.Pickups.Count;
            Lights = level.Lights.Count;
            Trees = CountProps(level, TreeKind);
            Snowmen = CountProps(level, SnowmanKind);
            Presents = CountProps(level, PresentKind);
            foreach (LevelPickup pickup in level.Pickups)
            {
                Wares += pickup.PriceCredits > 0 ? 1 : 0;
            }

            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    WalkableTiles += map.IsSolid(x, y) ? 0 : 1;
                }
            }

            ElevatorDistanceTiles = Vec2.Distance(level.BigStart, level.Elevator.Position) / level.TileSizePx;
            foreach (LevelZone zone in level.Zones)
            {
                if (zone.Kind == ZoneKind.Arena)
                {
                    float size = MathF.Max(1f, level.TileSizePx);
                    ArenaWidthTiles = MathF.Max(zone.WidthPx, 2f * zone.RadiusPx) / size;
                    ArenaHeightTiles = MathF.Max(zone.HeightPx, 2f * zone.RadiusPx) / size;
                }
            }
        }

        public string Level { get; }
        public int Shops { get; }
        public int Homes { get; }
        public int Bars { get; }
        public int SecretRooms { get; }
        public int Rooms { get; }
        public int Stations { get; }
        public int Spawns { get; }
        public int Pickups { get; }
        public int Lights { get; }

        /// <summary>Fundstücke mit einem Preis: die Auslage der Läden.</summary>
        public int Wares { get; }

        public int Trees { get; }
        public int Snowmen { get; }
        public int Presents { get; }

        /// <summary>Kacheln ohne Wand, Fenster und Leere; Möbel zählen nicht als Hindernis.</summary>
        public int WalkableTiles { get; }

        /// <summary>Luftlinie vom Start zum Aufzug.</summary>
        public float ElevatorDistanceTiles { get; }

        /// <summary>0, wenn es kein Kampfgebiet für einen Boss gibt.</summary>
        public float ArenaWidthTiles { get; }

        public float ArenaHeightTiles { get; }

        private static int CountRooms(LevelDef level, RoomKind kind)
        {
            int count = 0;
            foreach (LevelRoom room in level.Rooms)
            {
                count += room.Kind == kind ? 1 : 0;
            }

            return count;
        }

        private static int CountProps(LevelDef level, string kind)
        {
            int count = 0;
            foreach (LevelProp prop in level.Props)
            {
                count += prop.Kind == kind ? 1 : 0;
            }

            return count;
        }
    }
}
