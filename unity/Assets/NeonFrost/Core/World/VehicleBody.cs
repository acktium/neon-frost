using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Kennt den festen Körper fahrender Autos. Nur MotionService fragt danach: Autos kommen und gehen, darum stehen sie weder im
    /// Wegenetz noch in den Fragen nach freiem Platz. Kugeln fliegen über sie hinweg, wie in der Vorlage.
    /// </summary>
    internal static class VehicleBody
    {
        // Etwas kleiner als das Bild, damit niemand an der Luft neben dem Blech hängt.
        private const float HalfLengthPx = 44f;
        private const float HalfWidthPx = 17f;

        public static RectF Of(Vehicle vehicle)
        {
            Vec2 pos = vehicle.Position;
            float halfX = vehicle.Lane.IsHorizontal ? HalfLengthPx : HalfWidthPx;
            float halfY = vehicle.Lane.IsHorizontal ? HalfWidthPx : HalfLengthPx;
            return new RectF(pos.X - halfX, pos.Y - halfY, halfX * 2f, halfY * 2f);
        }

        /// <summary>Wie tief ein Kreis in Autos ragt; push ist der kürzeste Weg hinaus.</summary>
        public static float Depth(FloorState floor, Vec2 center, float radius, out Vec2 push)
        {
            float depth = 0f;
            push = Vec2.Zero;
            List<Vehicle> vehicles = floor.Traffic.VehicleList;
            for (int i = 0; i < vehicles.Count; i++)
            {
                if (Geometry.CircleOverlapsRect(center, radius, Of(vehicles[i]), out Vec2 way) && way.Length > depth)
                {
                    depth = way.Length;
                    push = way;
                }
            }

            return depth;
        }

        /// <summary>Weg zum näheren Ende des Autos, das ein Kreis berührt, Länge 1; null, wenn er keines berührt.</summary>
        public static Vec2 WayAround(FloorState floor, Vec2 center, float radius)
        {
            List<Vehicle> vehicles = floor.Traffic.VehicleList;
            for (int i = 0; i < vehicles.Count; i++)
            {
                if (Geometry.CircleOverlapsRect(center, radius, Of(vehicles[i])))
                {
                    float along = Vec2.Dot(center - vehicles[i].Position, vehicles[i].Heading);
                    return vehicles[i].Heading * (along >= 0f ? 1f : -1f);
                }
            }

            return Vec2.Zero;
        }

        /// <summary>
        /// Schritt zur Seite für jemanden, der dem fahrenden Auto im Weg steht; null, wenn es an ihm vorbeifährt.
        /// </summary>
        /// <param name="aheadPx">So weit vor der Stoßstange weicht er schon aus.</param>
        public static Vec2 SideStep(Vehicle vehicle, Vec2 pos, float radius, float aheadPx)
        {
            Vec2 offset = pos - vehicle.Position;
            float along = Vec2.Dot(offset, vehicle.Heading);
            float side = Vec2.Cross(vehicle.Heading, offset);
            bool isInTheWay = along > -HalfLengthPx - radius && along < HalfLengthPx + radius + aheadPx
                && MathF.Abs(side) < HalfWidthPx + radius;
            return isInTheWay ? vehicle.Heading.Perpendicular * (side >= 0f ? 1f : -1f) : Vec2.Zero;
        }
    }
}
