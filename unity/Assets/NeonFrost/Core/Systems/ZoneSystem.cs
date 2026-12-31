using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt Zonen wirken: Explosionen, sobald ihr Zünder abgelaufen ist, Feuer im Takt. Was dabei neu entsteht, wirkt im
    /// nächsten Schritt; darum endet jede Kettenreaktion, sobald nichts Neues mehr zündet.
    /// </summary>
    internal static class ZoneSystem
    {
        internal static void Step(FloorContext c)
        {
            foreach (Zone zone in c.Floor.ZoneList)
            {
                if (zone.Effect == ZoneEffect.Fire)
                {
                    StepFire(c, zone);
                }
                else
                {
                    StepBlast(c, zone);
                }
            }
        }

        private static void StepFire(FloorContext c, Zone zone)
        {
            ZoneState state = zone.State;
            state.SecondsLeft -= c.Dt;
            state.TickLeft -= c.Dt;
            zone.Removed = state.SecondsLeft <= 0f;
            if (state.TickLeft > 0f)
            {
                return;
            }

            state.TickLeft += c.Tuning.Combat.FireZoneTickSeconds;
            foreach (Player player in c.Floor.PlayerList)
            {
                Burn(c, zone, player);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                Burn(c, zone, npc);
            }
        }

        private static void Burn(FloorContext c, Zone zone, Actor target)
        {
            if (!target.IsStanding || Vec2.Distance(target.Pos, zone.Pos) > zone.Radius + target.Radius * c.Tuning.Combat.FireBodyFactor)
            {
                return;
            }

            HitResult result = DamageService.Apply(c, target, new HitRequest
            {
                SourceId = zone.State.SourceId,
                Side = zone.State.Side,
                Damage = zone.State.Damage,
                Type = DamageType.Fire,
                Flags = HitFlags.OverTime,
                Pos = target.Pos
            });
            if (result.IsApplied)
            {
                StatusService.Start(c, target, StatusKind.Burning, c.Tuning.Combat.FireZoneBurnSeconds, zone.State.SourceId,
                    zone.State.Side);
            }
        }

        private static void StepBlast(FloorContext c, Zone zone)
        {
            zone.State.FuseLeft -= c.Dt;
            if (zone.State.FuseLeft > 0f)
            {
                return;
            }

            zone.Removed = true;
            c.Emit(new SimEvent(SimEventKind.Explosion, zone.State.SourceId, pos: zone.Pos, amount: zone.Radius,
                amount2: zone.State.Damage));
            NoiseService.Make(c, zone.Pos, c.Tuning.Combat.ExplosionNoiseRadiusPx, zone.State.SourceId,
                cause: NoiseCause.Explosion);

            // Erst die Wände, dann der Rest: Was die Explosion einreißt, schützt niemanden mehr dahinter.
            if (zone.State.DamagesTiles)
            {
                BlastTiles(c, zone);
            }

            if (zone.State.DamagesWorld)
            {
                BlastProps(c, zone);
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                Blast(c, zone, player);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                Blast(c, zone, npc);
            }
        }

        private static void Blast(FloorContext c, Zone zone, Actor target)
        {
            float distance = MathF.Max(0f, Vec2.Distance(target.Pos, zone.Pos) - target.Radius);
            if (!target.IsStanding || distance > zone.Radius || !LineOfSight.IsClear(c.Floor, zone.Pos, target.Pos, ignoresProps: true))
            {
                return;
            }

            float factor = Falloff(c, zone, distance);
            Vec2 away = target.Pos - zone.Pos;
            DamageService.Apply(c, target, new HitRequest
            {
                SourceId = zone.State.SourceId,
                Side = zone.State.Side,
                Damage = zone.State.Damage * factor,
                Type = DamageType.Explosive,
                AmbushFactor = zone.State.AmbushFactor,
                Flags = HitFlags.Explosion,
                Pos = target.Pos,
                Direction = away.LengthSquared > 0f ? away.Normalized : Vec2.Zero,
                Knockback = zone.State.KnockbackPxPerSecond,
                Weapon = zone.State.Weapon
            });
        }

        private static void BlastProps(FloorContext c, Zone zone)
        {
            CombatTuning combat = c.Tuning.Combat;
            foreach (Prop prop in c.Floor.PropList)
            {
                Vec2 nearest = prop.Body.ClosestPoint(zone.Pos);
                float distance = Vec2.Distance(nearest, zone.Pos);
                if (distance <= zone.Radius + combat.ExplosionPropReachPx
                    && LineOfSight.IsClear(c.Floor, zone.Pos, nearest, ignoresProps: true))
                {
                    float nearness = MathF.Max(0f, 1f - distance / (zone.Radius + combat.ExplosionPropFalloffPx));
                    float damage = zone.State.Damage * nearness * combat.ExplosionPropDamageFactor;
                    PropDamageService.Damage(c, prop, damage, zone.State.SourceId, zone.State.Side);
                }
            }
        }

        private static void BlastTiles(FloorContext c, Zone zone)
        {
            TileMap map = c.Map;
            CombatTuning combat = c.Tuning.Combat;
            float reach = zone.Radius + combat.ExplosionTileReachPx;
            int bottom = map.ToTile(zone.Pos.Y + reach);
            int right = map.ToTile(zone.Pos.X + reach);
            for (int y = map.ToTile(zone.Pos.Y - reach); y <= bottom; y++)
            {
                for (int x = map.ToTile(zone.Pos.X - reach); x <= right; x++)
                {
                    float distance = Vec2.Distance(map.RectOf(x, y).ClosestPoint(zone.Pos), zone.Pos);
                    if (distance <= reach)
                    {
                        float nearness = 1f - distance / reach;
                        float damage = combat.ExplosionTileDamage + combat.ExplosionTileCenterDamage * nearness;
                        TileService.Damage(c, x, y, damage, zone.State.SourceId, isTool: true);
                    }
                }
            }
        }

        private static float Falloff(FloorContext c, Zone zone, float distance)
        {
            return MathUtil.Lerp(1f, c.Tuning.Combat.ExplosionEdgeDamageFactor, distance / zone.Radius);
        }
    }
}
