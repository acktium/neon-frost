using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Weapons
{
    /// <summary>Findet das nächste zerstörbare Prop in einem Kegel, das keine Wand und kein anderes Prop verdeckt.</summary>
    internal static class PropSearch
    {
        /// <param name="needsBulletBody">Wahr: Nur Props, die auch Kugeln aufhalten.</param>
        public static Prop Nearest(FloorContext c, Vec2 origin, Vec2 direction, float halfAngle, float range, bool needsBulletBody)
        {
            Prop best = null;
            float bestDistance = float.MaxValue;
            foreach (Prop prop in c.Floor.PropList)
            {
                if (!prop.HasBody || !prop.Def.IsDestructible || needsBulletBody && !prop.Def.BlocksBullets)
                {
                    continue;
                }

                Vec2 nearest = prop.Body.ClosestPoint(origin);
                float distance = Vec2.Distance(origin, nearest);
                if (distance < bestDistance && Geometry.CircleOverlapsSector(nearest, 0f, origin, direction, halfAngle, range)
                    && IsReachable(c, origin, nearest, prop))
                {
                    best = prop;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static bool IsReachable(FloorContext c, Vec2 origin, Vec2 point, Prop prop)
        {
            return !Collision.FindBulletHit(c.Floor, origin, point, out WorldHit hit) || hit.Prop == prop;
        }
    }
}
