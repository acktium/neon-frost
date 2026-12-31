using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Was ein geworfener Gegenstand tut, wenn er liegen bleibt, zündet oder jemanden trifft.</summary>
    internal interface IThrownEffect
    {
        void Land(FloorContext c, Player thrower, Vec2 pos);
    }

    /// <summary>Beschreibt einen Wurf.</summary>
    internal struct ThrowSpec
    {
        public Vec2 Direction;
        public float SpeedPxPerSecond;
        public float FlightSeconds;
        public int Bounces;
        public float RadiusPx;
        public ColorRgb Color;
    }

    /// <summary>
    /// Wirft Granaten, Flaschen und Geschenke. Sie fliegen als Geschoss ohne eigenen Schaden; endet der Flug, wirkt der
    /// Gegenstand im nächsten Schritt genau dort. Wer etwas wirft, gibt seine Tarnung auf.
    /// </summary>
    internal static class Throwing
    {
        public const string Sprite = "fx/projectile_round";

        // Der Zünder beendet den Flug, nie die Weite; sie bekommt nur genug Vorrat.
        private const float RangeReserveFactor = 2f;

        public static void Throw(FloorContext c, Player player, IThrownEffect effect, in ThrowSpec spec)
        {
            Vec2 start = Muzzle.Find(c, player.Pos, spec.Direction);
            var projectile = new Projectile(c.Floor.NextId())
            {
                Pos = start,
                PrevPos = start,
                Velocity = spec.Direction * spec.SpeedPxPerSecond,
                Radius = spec.RadiusPx,
                Sprite = Sprite,
                Color = spec.Color
            };
            projectile.State.SourceId = player.Id;
            projectile.State.Side = SourceSide.Brother;
            projectile.State.DamageType = DamageType.Explosive;
            projectile.State.FuseLeft = spec.FlightSeconds;
            projectile.State.BouncesLeft = spec.Bounces;
            projectile.State.RangeLeft = spec.SpeedPxPerSecond * spec.FlightSeconds * RangeReserveFactor;
            c.Floor.NewProjectiles.Add(projectile);
            player.Ability.ThrownList.Add(new ThrownObject(projectile, effect));
            Cloaking.Break(c, player);
        }

        /// <summary>Lässt gelandete Würfe wirken, auch wenn der Werfer inzwischen am Boden liegt.</summary>
        public static void Step(FloorContext c, Player player)
        {
            List<ThrownObject> thrown = player.Ability.ThrownList;
            for (int i = 0; i < thrown.Count; i++)
            {
                Projectile projectile = thrown[i].Projectile;
                if (!projectile.Removed && TouchesSomeone(c, projectile))
                {
                    projectile.Removed = true;
                }

                if (projectile.Removed)
                {
                    IThrownEffect effect = thrown[i].Effect;
                    thrown.RemoveAt(i);
                    i--;
                    effect.Land(c, player, projectile.Pos);
                }
            }
        }

        /// <summary>Explosion eines Bruders; sein Radiusbonus gilt für jede.</summary>
        public static void Explode(FloorContext c, Player player, Vec2 pos, float radiusPx, float damage)
        {
            ZoneService.Explode(c, new BlastRequest
            {
                Pos = pos,
                Radius = PlayerStats.Of(c, player, Stat.ExplosionRadius, radiusPx),
                Damage = damage,
                SourceId = player.Id,
                Side = SourceSide.Brother
            });
        }

        private static bool TouchesSomeone(FloorContext c, Projectile projectile)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && !npc.IsAlly
                    && Geometry.CirclesOverlap(npc.Pos, npc.Radius, projectile.Pos, projectile.Radius))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
