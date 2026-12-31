using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains.BossAttacks
{
    /// <summary>Kugelringe: Jeder Ring ist um eine halbe Lücke versetzt; langsam genug, um hindurchzugehen.</summary>
    internal sealed class BulletRingAttack : BossAttack
    {
        private readonly int rings;
        private readonly float ringGapSeconds;
        private readonly int bulletsPerRing;
        private readonly BossBullet bullet;

        public BulletRingAttack(FieldReader r) : base(r)
        {
            rings = r.Int("rings", 1, 5, "Ringe");
            ringGapSeconds = r.Float("ringGapSeconds", 0.3f, 3f, "Abstand zweier Ringe");
            bulletsPerRing = r.Int("bulletsPerRing", 3, 24, "Kugeln je Ring");
            bullet = new BossBullet(
                r.Float(PlannedBossAttacks.ProjectileSpeedField, 50f, 1000f, "Tempo der Kugeln"),
                r.Float(PlannedBossAttacks.ProjectileRangeField, 50f, 2000f, "Flugweite der Kugeln"),
                r.Float("projectileRadiusPx", 1f, 20f, "Trefferradius der Kugeln"),
                r.Float("damage", 1f, 200f, "Schaden je Kugel"),
                r.Enum<DamageType>("damageType", "Schadensart"));
        }

        public override void Announce(FloorContext c, Npc boss, Player target)
        {
            AnnounceShape(c, boss, target, AttackShape.Circle, 0f, bullet.RangePx, pattern: AttackPattern.Ring);
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            BossState fight = boss.BossFight;
            fight.AttackTimer -= c.Dt;
            if (fight.AttackTimer > 0f)
            {
                return false;
            }

            float gap = MathUtil.TwoPi / bulletsPerRing;
            float start = fight.AttackDirection.Angle + fight.AttackCounter * gap * 0.5f;
            for (int i = 0; i < bulletsPerRing; i++)
            {
                BossHits.Shoot(c, boss, Vec2.FromAngle(start + i * gap), bullet);
            }

            fight.AttackTimer += ringGapSeconds;
            fight.AttackCounter++;
            return fight.AttackCounter >= rings;
        }
    }
}
