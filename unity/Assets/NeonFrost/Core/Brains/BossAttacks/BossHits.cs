using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains.BossAttacks
{
    /// <summary>Hält, was mehrere Bossangriffe brauchen: Schaden mit Phasenfaktor, eine Kugel, eine markierte Bombe.</summary>
    internal static class BossHits
    {
        public const string BulletSprite = "fx/bullet_large";

        /// <summary>Schaden eines Angriffs mit Implantaten der Brüder (stecken schon in DamageFactor) und Phase.</summary>
        public static float DamageOf(Npc boss, float damage)
        {
            return damage * boss.DamageFactor * boss.Boss.Phases[boss.BossFight.Phase].DamageFactor;
        }

        public static HitResult Strike(FloorContext c, Npc boss, Player player, float damage, DamageType type, float knockback)
        {
            Vec2 away = player.Pos - boss.Pos;
            return DamageService.Apply(c, player, new HitRequest
            {
                SourceId = boss.Id,
                Side = SourceSide.Npc,
                Damage = DamageOf(boss, damage),
                Type = type,
                Pos = player.Pos,
                Direction = away.LengthSquared > 0f ? away.Normalized : boss.Facing,
                Knockback = knockback
            });
        }

        /// <summary>Verschießt eine langsame, große Kugel vom Rand des Bosses aus.</summary>
        public static void Shoot(FloorContext c, Npc boss, Vec2 direction, in BossBullet bullet)
        {
            Vec2 muzzle = boss.Pos + direction * boss.Radius;
            if (c.Floor.ProjectileList.Count + c.Floor.NewProjectiles.Count >= c.Tuning.Combat.MaxProjectiles
                || Collision.FindBulletHit(c.Floor, boss.Pos, muzzle, out _))
            {
                return;
            }

            var projectile = new Projectile(c.Floor.NextId())
            {
                Pos = muzzle,
                PrevPos = muzzle,
                Velocity = direction * bullet.SpeedPxPerSecond,
                Radius = bullet.RadiusPx,
                Sprite = BulletSprite,
                Color = c.Tuning.Feedback.BossBulletColor
            };
            ProjectileState state = projectile.State;
            state.SourceId = boss.Id;
            state.Side = SourceSide.Npc;
            state.Damage = DamageOf(boss, bullet.Damage);
            state.DamageType = bullet.Type;
            state.BonusFactor = 1f;
            state.AmbushFactor = 1f;
            state.RangeLeft = bullet.RangePx;
            state.TargetsLeft = 1;
            c.Floor.NewProjectiles.Add(projectile);
        }

        /// <summary>Legt eine sichtbare Marke mit Zünder; mit sparesWorld bleibt die Welt heil.</summary>
        public static void Mark(FloorContext c, Npc boss, Vec2 pos, float radius, float damage, float fuseSeconds,
            bool sparesWorld)
        {
            ZoneService.Explode(c, new BlastRequest
            {
                Pos = pos,
                Radius = radius,
                Damage = DamageOf(boss, damage),
                SourceId = boss.Id,
                Side = SourceSide.Npc,
                FuseSeconds = fuseSeconds,
                SparesWorld = sparesWorld
            });
        }
    }

    /// <summary>Beschreibt die Kugeln eines Bossangriffs.</summary>
    internal readonly struct BossBullet
    {
        public readonly float SpeedPxPerSecond;
        public readonly float RangePx;
        public readonly float RadiusPx;
        public readonly float Damage;
        public readonly DamageType Type;

        public BossBullet(float speed, float range, float radius, float damage, DamageType type)
        {
            SpeedPxPerSecond = speed;
            RangePx = range;
            RadiusPx = radius;
            Damage = damage;
            Type = type;
        }
    }
}
