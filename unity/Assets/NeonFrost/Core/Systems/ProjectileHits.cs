using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.HitEffects;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;
using NeonFrost.Core.Weapons;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Sagt, was geschieht, wenn ein Geschoss eine Figur, ein Prop oder eine Kachel berührt oder sein Weg endet: treffen,
    /// zurückgeworfen werden, abprallen, einschlagen.
    /// </summary>
    internal static class ProjectileHits
    {
        // Lärm am Aufprall macht nur die Ablenkungsflasche.
        private const string BottleSound = "glass";

        // Nach einem Abprall beginnt die Reststrecke knapp vor der Wand, sonst stieße sie sofort wieder an.
        private const float BounceGapPx = 0.5f;

        /// <summary>Wirft dieser Bruder fremde Kugeln gerade zurück, mit der Klinge im Schwung? Die Rolle macht DeflectingRoll.</summary>
        public static bool Deflects(FloorContext c, Projectile projectile, Player player)
        {
            ProjectileState state = projectile.State;
            if (state.Side == SourceSide.Brother || state.IsLobbed || state.IsFlame || player.Mode == PlayerMode.Rolling)
            {
                return false;
            }

            Attack melee = player.Weapons.Melee == null ? null : c.Blocks.Weapon(player.Weapons.Melee.Id).Attack;
            return player.Weapons.SwingLeft > 0f && melee != null && melee.DeflectsBullets;
        }

        public static void HitActor(FloorContext c, Projectile projectile, Actor target)
        {
            if (target is Player player && Deflects(c, projectile, player))
            {
                ThrowBack(c, projectile, player);
                return;
            }

            projectile.State.HitList.Add(target.Id);
            if (!ReplacesHitDamage(c, projectile.State))
            {
                DamageService.Apply(c, target, RequestOf(c, projectile));
            }

            projectile.State.TargetsLeft--;
            if (projectile.State.TargetsLeft <= 0)
            {
                End(c, projectile, target, "");
            }
        }

        public static HitRequest RequestOf(FloorContext c, Projectile projectile)
        {
            ProjectileState state = projectile.State;
            return new HitRequest
            {
                SourceId = state.SourceId,
                Side = state.Side,
                Damage = state.Damage * DistanceFactor(c, state),
                Type = state.DamageType,
                BonusFactor = state.BonusFactor,
                AmbushFactor = state.AmbushFactor,
                Flags = (state.IsCrit ? HitFlags.Crit : HitFlags.None) | (state.IsDeflected ? HitFlags.Deflected : HitFlags.None),
                Pos = projectile.Pos,
                Direction = projectile.Velocity.Normalized,
                Knockback = state.KnockbackPxPerSecond,
                Weapon = state.Weapon
            };
        }

        public static void HitWorld(FloorContext c, Projectile projectile, in WorldHit wall)
        {
            ProjectileState state = projectile.State;
            projectile.Pos = wall.Pos + wall.Normal * BounceGapPx;
            string key = wall.Prop != null ? wall.Prop.Def.Id : c.Map.At(wall.TileX, wall.TileY).Id;
            if (wall.Prop != null)
            {
                PropDamageService.Damage(c, wall.Prop, DamageToProp(c, state, wall.Prop), state.SourceId, state.Side);
            }
            else if (state.Damage > 0f)
            {
                WeaponTiles.HitByProjectile(c, wall.TileX, wall.TileY, state);
            }

            if (state.BouncesLeft <= 0)
            {
                End(c, projectile, null, key);
                return;
            }

            state.BouncesLeft--;
            projectile.Velocity -= wall.Normal * (2f * Vec2.Dot(projectile.Velocity, wall.Normal));
            c.Emit(new SimEvent(SimEventKind.Deflected, state.SourceId, pos: projectile.Pos, dir: projectile.Velocity.Normalized));
        }

        /// <summary>Lässt das Geschoss verschwinden und zündet, was die Waffe am Einschlag auslöst.</summary>
        /// <param name="target">Getroffene Figur oder null.</param>
        /// <param name="surface">Kennung der getroffenen Kachel oder des Props; leer in der Luft.</param>
        public static void End(FloorContext c, Projectile projectile, Actor target, string surface)
        {
            projectile.Removed = true;
            ProjectileState state = projectile.State;
            Vec2 direction = projectile.Velocity.Normalized;
            if (target == null)
            {
                c.Emit(new SimEvent(SimEventKind.Impact, state.SourceId, pos: projectile.Pos, dir: direction, key: surface));
            }

            NoiseService.Make(c, projectile.Pos, state.ImpactNoiseRadiusPx, state.SourceId);
            if (state.ImpactNoiseRadiusPx > 0f)
            {
                c.Emit(new SimEvent(SimEventKind.Sound, state.SourceId, pos: projectile.Pos, amount: 1f, key: BottleSound));
            }

            if (state.Weapon == null)
            {
                return;
            }

            float bonus = MathF.Min(state.BonusFactor, c.Tuning.Combat.MaxDamageFactor);
            var input = new HitEffectInput(state.SourceId, state.Side, state.Weapon, target, projectile.Pos, direction,
                state.Damage * bonus, killed: false, state.AmbushFactor);
            IReadOnlyList<HitEffect> effects = c.Blocks.Weapon(state.Weapon.Id).OnImpact;
            for (int i = 0; i < effects.Count; i++)
            {
                effects[i].Apply(c, input);
            }
        }

        /// <summary>Die Kugel gehört danach dem Bruder und fliegt schneller dorthin zurück, woher sie kam.</summary>
        private static void ThrowBack(FloorContext c, Projectile projectile, Player player)
        {
            ProjectileState state = projectile.State;
            projectile.Velocity = -projectile.Velocity * c.Tuning.Combat.DeflectedSpeedFactor;
            state.SourceId = player.Id;
            state.Side = SourceSide.Brother;
            state.Weapon = null;
            state.AmbushFactor = 1f;
            state.IsDeflected = true;
            state.TargetsLeft = 1;
            state.RangeLeft = projectile.Velocity.Length * c.Tuning.Combat.DeflectedSeconds;
            state.RangeTotal = state.RangeLeft;
            state.HitList.Clear();
            c.Emit(new SimEvent(SimEventKind.Deflected, player.Id, player.Id, projectile.Pos, projectile.Velocity.Normalized));
        }

        private static bool ReplacesHitDamage(FloorContext c, ProjectileState state)
        {
            if (state.Weapon == null)
            {
                return false;
            }

            IReadOnlyList<HitEffect> effects = c.Blocks.Weapon(state.Weapon.Id).OnImpact;
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i].ReplacesHitDamage)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Flammen wirken auf dem ersten Stück voll und werden dann bis zum Ende gleichmäßig schwächer.</summary>
        private static float DistanceFactor(FloorContext c, ProjectileState state)
        {
            if (state.FarDamageFactor >= 1f || state.RangeTotal <= 0f)
            {
                return 1f;
            }

            // Schützt vor dem Teilen durch null, wenn die ganze Weite voll wirkt.
            const float Least = 0.01f;
            float fading = MathF.Max(Least, 1f - c.Tuning.Combat.FlameFullRangeFraction);
            return MathUtil.Lerp(state.FarDamageFactor, 1f, MathUtil.Clamp01(state.RangeLeft / state.RangeTotal / fading));
        }

        private static float DamageToProp(FloorContext c, ProjectileState state, Prop prop)
        {
            if (state.IsLobbed || ReplacesHitDamage(c, state))
            {
                return 0f;
            }

            float damage = state.Damage * MathF.Min(state.BonusFactor, c.Tuning.Combat.MaxDamageFactor);
            if (state.IsFlame)
            {
                return Contains(c.Tuning.Combat.FlammableProps, prop.Def.Id) ? damage * c.Tuning.Combat.FlamePropDamageFactor : 0f;
            }

            return state.Side != SourceSide.Npc || Contains(c.Tuning.Combat.PropsHitByEnemies, prop.Def.Id) ? damage : 0f;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
