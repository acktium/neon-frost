using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Findet einen Platz, an dem eine Figur oder ein Fund wirklich liegen kann. Würfelt nicht: Gleiche Karte und gleicher
    /// Wunsch ergeben denselben Platz.
    /// </summary>
    internal static class FreeSpot
    {
        /// <summary>So weit sucht TryFind höchstens, wenn nichts anderes verlangt ist.</summary>
        public const float DefaultReachPx = 384f;

        // Feinheit der Suche: Abstand der Ringe und Richtungen je Ring.
        private const float RingPx = 8f;
        private const int Directions = 24;

        /// <summary>
        /// Nächster freier Platz um einen Wunschort. Zuerst zählen nur Plätze, zu denen von dort eine freie Linie führt, damit
        /// nichts auf der anderen Seite einer Wand landet; erst wenn es keinen gibt, irgendeiner. Steckt der Wunschort selbst in
        /// einer Wand, gilt gleich der nächste.
        /// </summary>
        public static bool TryFind(FloorState floor, Vec2 wish, float radius, out Vec2 spot, bool isFlying = false,
            float reachPx = DefaultReachPx)
        {
            spot = wish;
            if (Collision.IsFree(floor, wish, radius, isFlying))
            {
                return true;
            }

            bool isInWall = floor.Map.IsSolid(floor.Map.ToTile(wish.X), floor.Map.ToTile(wish.Y));
            bool isFound = false;
            for (float ring = RingPx; ring <= reachPx; ring += RingPx)
            {
                for (int i = 0; i < Directions; i++)
                {
                    float angle = MathUtil.TwoPi * i / Directions;
                    Vec2 candidate = wish + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * ring;
                    if (!Collision.IsFree(floor, candidate, radius, isFlying))
                    {
                        continue;
                    }

                    if (isInWall || LineOfSight.IsClear(floor, wish, candidate))
                    {
                        spot = candidate;
                        return true;
                    }

                    if (!isFound)
                    {
                        isFound = true;
                        spot = candidate;
                    }
                }
            }

            return isFound;
        }

        /// <summary>Wie TryFind; ohne freien Platz bleibt es beim Wunschort.</summary>
        public static Vec2 Near(FloorState floor, Vec2 wish, float radius, bool isFlying = false)
        {
            return TryFind(floor, wish, radius, out Vec2 spot, isFlying) ? spot : wish;
        }
    }
}
