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
    /// <summary>Schusskette: beginnt neben dem Ziel und schwenkt langsam darüber; der überstrichene Sektor ist angesagt.</summary>
    internal sealed class LaserSweepAttack : BossAttack
    {
        private readonly float lockSeconds;
        private readonly float startOffset;
        private readonly float turnPerSecond;
        private readonly int shots;
        private readonly float shotGapSeconds;
        private readonly BossBullet bullet;

        public LaserSweepAttack(FieldReader r) : base(r)
        {
            lockSeconds = r.Float("lockSeconds", 0f, 5f, "Zeitpunkt in der Ansage, ab dem die Richtung feststeht");
            startOffset = r.Float("startOffsetDegrees", 0f, 180f, "Startwinkel neben dem Ziel") * MathUtil.DegreesToRadians;
            turnPerSecond = r.Float("turnDegreesPerSecond", 5f, 180f, "Drehung in Grad je Sekunde") * MathUtil.DegreesToRadians;
            shots = r.Int("shots", 1, 60, "Schüsse");
            shotGapSeconds = r.Float("shotGapSeconds", 0.03f, 1f, "Abstand der Schüsse");
            bullet = new BossBullet(
                r.Float(PlannedBossAttacks.ProjectileSpeedField, 50f, 1000f, "Tempo der Schüsse"),
                r.Float(PlannedBossAttacks.ProjectileRangeField, 50f, 2000f, "Flugweite der Schüsse"),
                r.Float("projectileRadiusPx", 1f, 20f, "Trefferradius der Schüsse"),
                r.Float("damage", 1f, 200f, "Schaden je Schuss"), DamageType.Energy);
        }

        /// <summary>Halber Winkel, den der Schwenk überstreicht.</summary>
        private float HalfSweep => turnPerSecond * shotGapSeconds * (shots - 1) * 0.5f;

        public override void Announce(FloorContext c, Npc boss, Player target)
        {
            boss.Brain.StrafeSign = -boss.Brain.StrafeSign;
            AnnounceShape(c, boss, target, AttackShape.Sector, lockSeconds, bullet.RangePx, halfAngle: HalfSweep,
                pattern: AttackPattern.Sweep);
        }

        /// <summary>Die Ansage zeigt die Mitte des Schwenks, nicht seinen Anfang.</summary>
        public override Vec2 AimDirection(Npc boss, Vec2 toTarget)
        {
            return toTarget.Rotate(boss.Brain.StrafeSign * (HalfSweep - startOffset));
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            BossState fight = boss.BossFight;
            fight.AttackTimer -= c.Dt;
            if (fight.AttackTimer > 0f)
            {
                return false;
            }

            float turned = turnPerSecond * shotGapSeconds * fight.AttackCounter - HalfSweep;
            Vec2 direction = fight.AttackDirection.Rotate(boss.Brain.StrafeSign * turned);
            boss.Facing = direction;
            BossHits.Shoot(c, boss, direction, bullet);
            fight.AttackTimer += shotGapSeconds;
            fight.AttackCounter++;
            return fight.AttackCounter >= shots;
        }
    }
}
