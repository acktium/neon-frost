using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Lässt einen Boss durch zerstörbare Wände und Props brechen; der Rand der Karte und Beton halten.</summary>
    internal static class BossBreaker
    {
        // So weit vor seiner Mitte tastet er nach Hindernissen; etwas mehr als ein Schritt in einem Bild.
        private const float AheadPx = 14f;

        /// <summary>Bricht, was in Laufrichtung direkt vor ihm steht; wahr, wenn etwas nachgab.</summary>
        public static bool Break(FloorContext c, Npc boss, Vec2 direction)
        {
            Vec2 front = boss.Pos + direction * AheadPx;
            float radius = MotionService.CollisionRadius(c.Tuning, boss) + 1f;
            bool hasBroken = false;
            int right = c.Map.ToTile(front.X + radius);
            int bottom = c.Map.ToTile(front.Y + radius);
            for (int y = c.Map.ToTile(front.Y - radius); y <= bottom; y++)
            {
                for (int x = c.Map.ToTile(front.X - radius); x <= right; x++)
                {
                    if (c.Map.Contains(x, y) && c.Map.IsSolid(x, y)
                        && Vec2.Distance(c.Map.RectOf(x, y).ClosestPoint(front), front) <= radius)
                    {
                        hasBroken |= TileService.Damage(c, x, y, HitRequest.Overkill, boss.Id);
                    }
                }
            }

            foreach (Prop prop in c.Floor.PropList)
            {
                if (prop.HasBody && Vec2.Distance(prop.Body.ClosestPoint(front), front) <= radius)
                {
                    hasBroken |= PropDamageService.Damage(c, prop, HitRequest.Overkill, boss.Id, SourceSide.Npc);
                }
            }

            return hasBroken;
        }
    }
}
