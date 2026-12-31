using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Findet den Platz, an dem ein Fund zu sehen und zu greifen ist: nie in einer Wand und nie in einer Türschwelle, wo ihn
    /// die zufallende Tür verdeckte.
    /// </summary>
    internal static class LootSpot
    {
        // So viel Platz braucht ein Fund neben einer Wand.
        private const float RoomPx = 8f;
        private const int SideCount = 4;

        public static Vec2 Near(FloorState floor, Vec2 wish)
        {
            Door door = DoorAt(floor, wish);
            if (door != null)
            {
                return BesideDoor(floor, wish, door);
            }

            return floor.Map.IsSolid(floor.Map.ToTile(wish.X), floor.Map.ToTile(wish.Y)) ? FreeSpot.Near(floor, wish, RoomPx) : wish;
        }

        // Die nächste freie Seite der Schwelle.
        private static Vec2 BesideDoor(FloorState floor, Vec2 wish, Door door)
        {
            RectF tile = floor.Map.RectOf(door.TileX, door.TileY);
            Vec2 best = wish;
            float bestDistance = float.MaxValue;
            Vec2 side = Vec2.Down;
            for (int i = 0; i < SideCount; i++)
            {
                Vec2 spot = tile.Center + side * (tile.Width * 0.5f + RoomPx + 1f);
                float distance = Vec2.Distance(spot, wish);
                if (distance < bestDistance && DoorAt(floor, spot) == null && Collision.IsFree(floor, spot, RoomPx))
                {
                    best = spot;
                    bestDistance = distance;
                }

                side = side.Perpendicular;
            }

            return best;
        }

        private static Door DoorAt(FloorState floor, Vec2 pos)
        {
            int x = floor.Map.ToTile(pos.X);
            int y = floor.Map.ToTile(pos.Y);
            foreach (Door door in floor.DoorList)
            {
                if (door.TileX == x && door.TileY == y && !door.State.IsDestroyed)
                {
                    return door;
                }
            }

            return null;
        }
    }
}
