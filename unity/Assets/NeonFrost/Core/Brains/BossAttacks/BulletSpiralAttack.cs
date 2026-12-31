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
    /// <summary>Spirale: Die Arme drehen langsam in eine Richtung; wer mit der Lücke mitläuft, bleibt unverletzt.</summary>
    internal sealed class BulletSpiralAttack : BossAttack
    {
        private readonly int arms;
        private readonly float turnPerSecond;
        private readonly int shotsPerArm;
        private readonly float shotGapSeconds;
        private readonly BossBullet bullet;

        public BulletSpiralAttack(FieldReader r) : base(r)
        {
            arms = r.Int("arms", 1, 5, "Arme");
            turnPerSecond = r.Float("turnDegreesPerSecond", 5f, 180f, "Drehung in Grad je Sekunde") * MathUtil.DegreesToRadians;
            shotsPerArm = r.Int("shotsPerArm", 1, 40, "Kugeln je Arm");
            shotGapSeconds = r.Float("shotGapSeconds", 0.05f, 1f, "Abstand der Kugeln eines Arms");
            bullet = new BossBullet(
                r.Float(PlannedBossAttacks.ProjectileSpeedField, 50f, 1000f, "Tempo der Kugeln"),
                r.Float(PlannedBossAttacks.ProjectileRangeField, 50f, 2000f, "Flugweite der Kugeln"),
                r.Float("projectileRadiusPx", 1f, 20f, "Trefferradius der Kugeln"),
                r.Float("damage", 1f, 200f, "Schaden je Kugel"), DamageType.Energy);
        }

        public override void Announce(FloorContext c, Npc boss, Player target)
        {
            boss.Brain.StrafeSign = -boss.Brain.StrafeSign;
            AnnounceShape(c, boss, target, AttackShape.Circle, 0f, bullet.RangePx, pattern: AttackPattern.Spiral, arms: arms);
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            BossState fight = boss.BossFight;
            fight.AttackTimer -= c.Dt;
            if (fight.AttackTimer > 0f)
            {
                return false;
            }

            float turned = turnPerSecond * shotGapSeconds * fight.AttackCounter * boss.Brain.StrafeSign;
            for (int i = 0; i < arms; i++)
            {
                BossHits.Shoot(c, boss, fight.AttackDirection.Rotate(turned + i * MathUtil.TwoPi / arms), bullet);
            }

            fight.AttackTimer += shotGapSeconds;
            fight.AttackCounter++;
            return fight.AttackCounter >= shotsPerArm;
        }
    }

    /// <summary>Rechnet Grad aus den Inhaltsdateien ins Bogenmaß.</summary>
    internal static class Angles
    {
    }
}
