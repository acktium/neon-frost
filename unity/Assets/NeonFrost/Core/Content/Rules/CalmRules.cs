using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Core.Content.Rules
{
    /// <summary>
    /// Prüft alles, was die Brüder angreift, gegen die Ruhegrenzen aus tuning/calm.json (W-10). Reißt ein Gegner eine Grenze,
    /// wird der Gegner geändert, nicht die Grenze.
    /// </summary>
    internal sealed class CalmRules
    {
        private const string TooFast = "Der Kampf würde hektisch statt lesbar (W-10).";
        private const string TooSudden = "Die Brüder könnten den Angriff nicht kommen sehen (W-10).";
        private const string NoRest = "Es bliebe keine Atempause (W-10).";

        private readonly CalmTuning calm;

        public CalmRules(CalmTuning calm)
        {
            this.calm = calm;
        }

        public void Check(EnemyDef enemy, RuleReport report)
        {
            report.AtMost("speedPxPerSecond", enemy.SpeedPxPerSecond, calm.MaxSpeedPxPerSecond, "calm.maxSpeedPxPerSecond",
                "Gegner zu schnell", TooFast);
            EnemyAttackDef attack = enemy.Attack;
            if (attack == null)
            {
                return;
            }

            bool isShooter = attack.Shot != null;
            report.AtLeast("attack.windupSeconds", attack.WindupSeconds,
                isShooter ? calm.MinRangedWindupSeconds : calm.MinMeleeWindupSeconds,
                isShooter ? "calm.minRangedWindupSeconds" : "calm.minMeleeWindupSeconds", "Ansage zu kurz", TooSudden);
            report.AtLeast("attack.pauseMinSeconds", attack.PauseMinSeconds, calm.MinAttackPauseSeconds,
                "calm.minAttackPauseSeconds", "Pause zu kurz", NoRest);
            if (isShooter)
            {
                CheckProjectile("attack.shot.", attack.Shot.ProjectileSpeedPxPerSecond, attack.Shot.ProjectileRangePx, report);
                report.AtMost("attack.shot.projectilesPerShot", attack.Shot.ProjectilesPerShot, calm.MaxProjectilesPerShot,
                    "calm.maxProjectilesPerShot", "zu viele Kugeln je Schuss", TooFast);
            }
        }

        public void Check(PropDef prop, RuleReport report)
        {
            if (prop.Turret == null)
            {
                return;
            }

            CheckProjectile("turret.", prop.Turret.ProjectileSpeedPxPerSecond, prop.Turret.ProjectileRangePx, report);
            report.AtLeast("turret.lockSeconds", prop.Turret.LockSeconds, calm.MinTurretWindupSeconds,
                "calm.minTurretWindupSeconds", "Anvisieren zu kurz", TooSudden);
        }

        public void Check(BossDef boss, RuleReport report)
        {
            report.AtMost("speedPxPerSecond", boss.SpeedPxPerSecond, calm.MaxSpeedPxPerSecond, "calm.maxSpeedPxPerSecond",
                "Boss zu schnell", TooFast);
            foreach (BlockSpec answer in boss.RollAnswer)
            {
                CheckBossAttack(answer, report);
            }

            foreach (BossPhaseDef phase in boss.Phases)
            {
                foreach (BlockSpec attack in phase.Attacks)
                {
                    CheckBossAttack(attack, report);
                }
            }

            for (int i = 0; i < boss.Summons.Count; i++)
            {
                BossSummonDef summon = boss.Summons[i];
                report.AtMost("summons[" + i + "].countCoop", System.Math.Max(summon.CountCoop, summon.CountSolo), calm.MaxBossHelpers,
                    "calm.maxBossHelpers", "zu viele Helfer", TooFast);
            }

            CheckThresholds(boss, report);
        }

        public void Check(PsychoTuning psycho, RuleReport report)
        {
            foreach (PsychoAbilityDef ability in psycho.Abilities.All)
            {
                report.AtLeast("abilities." + ability.Id + ".windupSeconds", ability.WindupSeconds, calm.MinSpecialWindupSeconds,
                    "calm.minSpecialWindupSeconds", "Ansage zu kurz", TooSudden);
            }
        }

        /// <summary>Die Grenzen je Ebene brauchen für jede Ebene genau einen Wert.</summary>
        public void CheckFloorLists(int floorCount, RuleReport report)
        {
            CheckLength("shootersPerBrotherByFloor", calm.ShootersPerBrotherByFloor, floorCount, report);
            CheckLength("shootersTotalByFloor", calm.ShootersTotalByFloor, floorCount, report);
            CheckLength("brawlersPerBrotherByFloor", calm.BrawlersPerBrotherByFloor, floorCount, report);
        }

        private static void CheckLength(string field, IReadOnlyList<int> values, int floorCount, RuleReport report)
        {
            if (values.Count != floorCount)
            {
                report.Broken(field, "Liste passt nicht zur Zahl der Ebenen", values.Count + " Werte",
                    floorCount + " Werte (run.floorCount)", "Auf einer Ebene fehlte die Grenze.", "Trage je Ebene genau einen Wert ein.");
            }
        }

        private void CheckProjectile(string path, float speed, float range, RuleReport report)
        {
            report.AtMost(path + PlannedBossAttacks.ProjectileSpeedField, speed, calm.MaxProjectileSpeedPxPerSecond,
                "calm.maxProjectileSpeedPxPerSecond", "Gegnerkugel zu schnell", TooFast);
            report.AtMost(path + PlannedBossAttacks.ProjectileRangeField, range, calm.MaxProjectileRangePx,
                "calm.maxProjectileRangePx", "Gegnerkugel fliegt zu weit", "Treffer kämen von außerhalb des Bildes (W-10).");
        }

        private void CheckBossAttack(BlockSpec attack, RuleReport report)
        {
            string path = attack.Field + ".";
            float untilHit = attack.NumberOr(PlannedBossAttacks.AnnounceField, 0f) + attack.NumberOr(PlannedBossAttacks.FuseField, 0f);
            report.AtLeast(path + PlannedBossAttacks.AnnounceField, untilHit, calm.MinBossAnnounceSeconds,
                "calm.minBossAnnounceSeconds, Zünder eingerechnet", "Ansage zu kurz", TooSudden);
            report.AtLeast(path + PlannedBossAttacks.RecoveryField, attack.NumberOr(PlannedBossAttacks.RecoveryField, 0f),
                calm.MinBossRecoverySeconds, "calm.minBossRecoverySeconds", "Erholung zu kurz", NoRest);
            if (attack.Has(PlannedBossAttacks.ProjectileSpeedField))
            {
                CheckProjectile(path, attack.Number(PlannedBossAttacks.ProjectileSpeedField),
                    attack.Number(PlannedBossAttacks.ProjectileRangeField), report);
            }
        }

        private void CheckThresholds(BossDef boss, RuleReport report)
        {
            var thresholds = new List<KeyValuePair<string, float>>();
            for (int i = 0; i < boss.Phases.Count; i++)
            {
                float from = boss.Phases[i].FromHealthFraction;
                bool isOrdered = i == 0 ? from == 1f : from < boss.Phases[i - 1].FromHealthFraction;
                if (!isOrdered)
                {
                    report.Broken("phases[" + i + "].fromHealthFraction", "Phasen in falscher Folge", GermanNumber.Format(from),
                        "die erste 1, jede weitere kleiner als die vorige", "Eine Phase käme nie vor.", "Ordne die Phasen nach Leben.");
                }

                thresholds.Add(new KeyValuePair<string, float>("phases[" + i + "].fromHealthFraction", from));
            }

            for (int i = 0; i < boss.Summons.Count; i++)
            {
                thresholds.Add(new KeyValuePair<string, float>("summons[" + i + "].atHealthFraction", boss.Summons[i].AtHealthFraction));
            }

            thresholds.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 1; i < thresholds.Count; i++)
            {
                float gap = thresholds[i - 1].Value - thresholds[i].Value;
                // Helfer, die genau mit einer Phase kommen, gehören zu ihr: Das ist eine Wendung, nicht zwei.
                bool isSameTurn = gap == 0f && thresholds[i - 1].Key[0] != thresholds[i].Key[0];
                if (!isSameTurn && gap < calm.MinBossThresholdGap - ThresholdTolerance)
                {
                    report.Broken(thresholds[i].Key, "Boss-Schwellen zu dicht",
                        GermanNumber.Format((float)System.Math.Round(gap, RoundedDigits)) + " Abstand zu " + thresholds[i - 1].Key,
                        "mindestens " + GermanNumber.Format(calm.MinBossThresholdGap) + " (calm.minBossThresholdGap)",
                        "Zwei Wendungen fielen zusammen (W-10).", "Rücke die Schwellen auseinander.");
                }
            }
        }

        // Rundungsrest beim Abziehen zweier Anteile
        private const float ThresholdTolerance = 0.0005f;
        private const int RoundedDigits = 3;
    }
}
