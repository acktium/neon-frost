using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains.BossAttacks
{
    /// <summary>
    /// Basis aller Bossangriffe. BossBrain führt die Uhr und ruft in fester Folge Announce, dann Step bis zum Ende.
    /// Gemerktes steht in BossState (AttackCounter, AttackTimer, AttackDirection). Unveränderlich.
    /// </summary>
    internal abstract class BossAttack
    {
        private readonly int weight;
        private readonly bool mayRepeat;
        private readonly float minDistancePx;
        private readonly float maxDistancePx;
        private readonly float announceSeconds;
        private readonly float recoverySeconds;

        protected BossAttack(FieldReader r)
        {
            weight = r.Int("weight", 1, 10, "Gewicht bei der Auswahl");
            mayRepeat = r.BoolOr("mayRepeat", false, "darf zweimal nacheinander kommen");
            minDistancePx = r.FloatOr("minDistancePx", 0f, 2000f, 0f, "kleinste Entfernung zum Ziel für diesen Angriff");
            maxDistancePx = r.FloatOr("maxDistancePx", 0f, 2000f, 2000f, "größte Entfernung zum Ziel für diesen Angriff");
            announceSeconds = r.Float(PlannedBossAttacks.AnnounceField, 0.1f, 5f, "sichtbare Ansage, bevor etwas geschieht");
            recoverySeconds = r.Float(PlannedBossAttacks.RecoveryField, 0f, 10f,
                "Erholung danach: Der Boss steht still und ist angreifbar");
        }

        public int Weight => weight;

        public bool MayRepeat => mayRepeat;

        /// <summary>Dauer der Ansage in Sekunden; mindestens minBossAnnounceSeconds, bei Marken samt Zünder.</summary>
        public float AnnounceSeconds => announceSeconds;

        /// <summary>Dauer der Erholung danach in Sekunden; mindestens minBossRecoverySeconds.</summary>
        public virtual float RecoverySeconds(Npc boss)
        {
            return recoverySeconds;
        }

        /// <summary>Ergibt der Angriff gerade Sinn (Abstand, noch liegende Marken)? Reine Lesefunktion.</summary>
        public virtual bool CanStart(FloorContext c, Npc boss, Player target)
        {
            float distance = Vec2.Distance(boss.Pos, target.Pos);
            return distance >= minDistancePx && distance <= maxDistancePx;
        }

        /// <summary>Beginn der Ansage: legt AttackPlan über AttackDirector.Announce oder angekündigte Zonen an.</summary>
        public abstract void Announce(FloorContext c, Npc boss, Player target);

        /// <summary>Richtung der Ansage, während sie dem Ziel noch folgt; toTarget hat Länge 1.</summary>
        public virtual Vec2 AimDirection(Npc boss, Vec2 toTarget)
        {
            return toTarget;
        }

        /// <summary>In jedem Schritt nach der Ansage; wahr, sobald der Angriff vorbei ist.</summary>
        public abstract bool Step(FloorContext c, Npc boss);

        /// <summary>Typname eines Angriffs, der sofort danach mit eigener Ansage folgt; leer heißt: keiner.</summary>
        public virtual string FollowUp(Npc boss)
        {
            return "";
        }

        /// <summary>Sagt eine Form an, die am Boss beginnt; lockAfterSeconds zählt ab Beginn der Ansage.</summary>
        protected void AnnounceShape(FloorContext c, Npc boss, Player target, AttackShape shape, float lockAfterSeconds, float lengthPx,
            float halfWidthPx = 0f, float halfAngle = 0f, AttackPattern pattern = AttackPattern.None, int arms = 0)
        {
            float lockSeconds = MathUtil.Clamp(announceSeconds - lockAfterSeconds, 0f, announceSeconds);
            var plan = new AttackPlan(boss.Id, target.Id, AttackRightKind.Ranged, shape, announceSeconds, lockSeconds)
            {
                LengthPx = lengthPx,
                HalfWidthPx = halfWidthPx,
                HalfAngle = halfAngle,
                Pattern = pattern,
                Arms = arms,
                TurnSign = boss.Brain.StrafeSign
            };
            AttackDirector.Announce(c, plan, boss.Pos, AimDirection(boss, CombatMoves.Face(boss, target.Pos)));
        }
    }
}
