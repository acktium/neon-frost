using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Macht aus dem Zickzack von Kachel zu Kachel einen Weg, wie ihn ein Mensch ginge.</summary>
    internal static class PathSmoother
    {
        /// <summary>
        /// Lässt jeden Wegpunkt weg, den man geradeaus überspringen kann. Geschätzt wird nichts: Jede Abkürzung ist mit dem
        /// ganzen Körper abgeschritten.
        /// </summary>
        public static void Smooth(FloorState floor, in PathQuery query, List<Vec2> path, int maxPoints, float maxPx)
        {
            Vec2 from = query.From;
            int kept = 0;
            int index = 0;
            while (index < path.Count)
            {
                int best = index;
                for (int i = System.Math.Min(path.Count - 1, index + maxPoints); i > index; i--)
                {
                    if (Vec2.Distance(from, path[i]) <= maxPx
                        && SweepTest.IsClear(floor, from, path[i], query.Radius, query.IsFlying, query.CanOpenLocked))
                    {
                        best = i;
                        break;
                    }
                }

                from = path[best];
                path[kept] = from;
                kept++;
                index = best + 1;
            }

            path.RemoveRange(kept, path.Count - kept);
        }
    }
}
