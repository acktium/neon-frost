using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Weapons
{
    /// <summary>
    /// Führt einen Schwung aus, gleich ob Keule oder Säge: jede Figur im Sektor einmal, dazu bei den Brüdern das nächste
    /// Prop oder die nächste Kachel davor.
    /// </summary>
    internal static class MeleeSweep
    {
        // Ein Schwung streift auch Kacheln, die nicht genau voraus liegen.
        private const float SideRayAngle = 0.4f;

        /// <param name="reachPx">Reichweite der Waffe; mit Ansage gilt deren Länge.</param>
        /// <param name="halfAngle">Halber Winkel des Schwungs im Bogenmaß.</param>
        public static void Execute(FloorContext c, in AttackUse use, float reachPx, float halfAngle)
        {
            float reach = use.Plan == null ? reachPx * use.ReachFactor : use.Plan.LengthPx;
            Vec2 origin = use.Plan == null ? use.Origin : use.Plan.Origin;
            Vec2 direction = use.Plan == null ? use.Direction : use.Plan.Direction;
            c.Emit(new SimEvent(SimEventKind.Swing, use.SourceId, pos: origin, dir: direction, amount: reach, amount2: halfAngle,
                key: use.Weapon.Id, flags: use.Flags));
            foreach (Player player in c.Floor.PlayerList)
            {
                TryHit(c, use, player, origin, direction, halfAngle, reach);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                TryHit(c, use, npc, origin, direction, halfAngle, reach);
            }

            if (use.Side == SourceSide.Brother)
            {
                HitWorld(c, use, origin, direction, halfAngle, reach);
            }
        }

        private static void TryHit(FloorContext c, in AttackUse use, Actor target, Vec2 origin, Vec2 direction, float halfAngle,
            float reach)
        {
            bool isCovered = use.Plan == null
                ? Geometry.CircleOverlapsSector(target.Pos, target.Radius, origin, direction, halfAngle, reach)
                : use.Plan.Covers(target.Pos, target.Radius);
            if (target.Id == use.SourceId || !target.IsStanding || !isCovered || !LineOfSight.IsClear(c.Floor, origin, target.Pos))
            {
                return;
            }

            Vec2 push = target.Pos - origin;
            AttackHits.Strike(c, use, target, push.LengthSquared > 0f ? push.Normalized : direction, 1f, HitFlags.Melee);
        }

        /// <summary>Nur das Nächste zählt: Ein Schwung räumt nicht das halbe Zimmer leer.</summary>
        private static void HitWorld(FloorContext c, in AttackUse use, Vec2 origin, Vec2 direction, float halfAngle, float reach)
        {
            float damage = use.Damage * MathF.Min(use.BonusFactor, c.Tuning.Combat.MaxDamageFactor);
            Prop prop = PropSearch.Nearest(c, origin, direction, halfAngle, reach, needsBulletBody: false);
            float propDistance = prop == null ? float.MaxValue : Vec2.Distance(origin, prop.Body.ClosestPoint(origin));
            if (FindTile(c, origin, direction, MathF.Min(halfAngle, SideRayAngle), reach, out WorldHit tile)
                && tile.T * reach < propDistance)
            {
                WeaponTiles.HitByMelee(c, tile.TileX, tile.TileY, use.Weapon, damage, use.SourceId);
            }
            else if (prop != null)
            {
                PropDamageService.Damage(c, prop, damage, use.SourceId, use.Side);
            }
        }

        /// <summary>Was genau voraus liegt, hat Vorrang; erst dann zählen die Seiten.</summary>
        private static bool FindTile(FloorContext c, Vec2 origin, Vec2 direction, float sideAngle, float reach, out WorldHit hit)
        {
            return IsTile(c, origin, direction, reach, out hit)
                || IsTile(c, origin, direction.Rotate(sideAngle), reach, out hit)
                || IsTile(c, origin, direction.Rotate(-sideAngle), reach, out hit);
        }

        private static bool IsTile(FloorContext c, Vec2 origin, Vec2 direction, float reach, out WorldHit hit)
        {
            return Collision.FindBulletHit(c.Floor, origin, origin + direction * reach, out hit) && hit.Prop == null;
        }
    }
}
