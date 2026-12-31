using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>Sucht Orte, an denen mitten im Spiel jemand dazukommen darf: frei, außer Sicht, erreichbar und nicht zu nah.</summary>
    internal static class SpawnSpots
    {
        // Suche nach freiem Platz: Versuche, nötiger Körperplatz und die Plätze für Begleiter ringsum.
        private const int Attempts = 24;
        private const float BodyPx = 20f;
        private const float BesidePx = 34f;
        private const int BesideDirections = 6;
        private const int DoorSides = 4;

        /// <param name="center">Ort, zu dem die Neuen wollen.</param>
        /// <param name="brotherMinPx">Kleinster Abstand zu jedem Bruder.</param>
        /// <param name="canOpenLocked">Dürfen die Neuen durch verriegelte Türen (DoorRights)?</param>
        public static bool TryFind(FloorContext c, Vec2 center, float minPx, float maxPx, float brotherMinPx, out Vec2 spot,
            bool hidden = true, bool canOpenLocked = false)
        {
            var path = new List<Vec2>();
            for (int i = 0; i < Attempts; i++)
            {
                spot = center + Vec2.FromAngle(c.World.Range(0f, MathUtil.TwoPi), c.World.Range(minPx, maxPx));
                spot = c.Map.CenterOf(c.Map.ToTile(spot.X), c.Map.ToTile(spot.Y));
                if (IsAllowed(c, spot, brotherMinPx, hidden) && CanReach(c, spot, center, canOpenLocked, path))
                {
                    return true;
                }
            }

            spot = center;
            return false;
        }

        /// <summary>Freier Platz neben einem Ort, je Nummer ein anderer; ist keiner frei, der Ort selbst.</summary>
        public static Vec2 Beside(FloorContext c, Vec2 spot, int number)
        {
            if (number == 0)
            {
                return spot;
            }

            for (int i = 0; i < BesideDirections; i++)
            {
                Vec2 next = spot + Vec2.FromAngle((number + i) * MathUtil.TwoPi / BesideDirections, BesidePx);
                if (Collision.IsFree(c.Floor, next, BodyPx))
                {
                    return next;
                }
            }

            return spot;
        }

        /// <summary>
        /// Platz neben der nächsten Tür, die zwischen minPx und maxPx vom Ziel liegt: So sieht und hört man, woher sie kommen.
        /// </summary>
        public static bool TryFindDoor(FloorContext c, Vec2 center, float minPx, float maxPx, float brotherMinPx, bool canOpenLocked,
            out Vec2 spot)
        {
            var path = new List<Vec2>();
            spot = center;
            float best = maxPx;
            foreach (Door door in c.Floor.DoorList)
            {
                Vec2 middle = c.Map.CenterOf(door.TileX, door.TileY);
                float distance = Vec2.Distance(middle, center);
                if (door.State.IsDestroyed || distance <= minPx || distance >= best)
                {
                    continue;
                }

                for (int side = 0; side < DoorSides; side++)
                {
                    Vec2 beside = middle + Vec2.FromAngle(side * MathUtil.TwoPi / DoorSides, c.Map.TileSize);
                    if (IsAllowed(c, beside, brotherMinPx, true) && CanReach(c, beside, center, canOpenLocked, path))
                    {
                        spot = beside;
                        best = distance;
                        break;
                    }
                }
            }

            return best < maxPx;
        }

        private static bool CanReach(FloorContext c, Vec2 from, Vec2 to, bool canOpenLocked, List<Vec2> path)
        {
            return PathFinder.TryFind(c.Floor, new PathQuery { From = from, To = to, CanOpenLocked = canOpenLocked }, path);
        }

        private static bool IsAllowed(FloorContext c, Vec2 spot, float brotherMinPx, bool hidden)
        {
            int x = c.Map.ToTile(spot.X);
            int y = c.Map.ToTile(spot.Y);
            if (!c.Map.Contains(x, y) || !Collision.IsFree(c.Floor, spot, BodyPx))
            {
                return false;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                if (Vec2.Distance(player.Pos, spot) < brotherMinPx || hidden && LineOfSight.IsClear(c.Floor, player.Pos, spot))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
