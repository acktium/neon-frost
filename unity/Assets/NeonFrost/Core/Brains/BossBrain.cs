using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains.BossAttacks;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Führt einen Boss durch seinen festen Takt: annähern, ansagen, ausführen, erholen. Phasen und Helfer wechseln nur
    /// zwischen zwei Angriffen. Jeder Angriff steht in einem eigenen Baustein; die Auswahl steht in BossChoice.
    /// </summary>
    internal static class BossBrain
    {
        public const string AnswerNotice = "notices.boss_charge";

        public static void Think(FloorContext c, Npc boss)
        {
            BossState fight = boss.BossFight;
            for (int i = 0; i < fight.TouchPauseLeft.Length; i++)
            {
                fight.TouchPauseLeft[i] = MathF.Max(0f, fight.TouchPauseLeft[i] - c.Dt);
            }

            Player target = FindTarget(c, boss);
            if (target == null)
            {
                Interrupt(c, boss);
                return;
            }

            if (TryAnswerRoll(c, boss, target))
            {
                return;
            }

            fight.StepLeft -= c.Dt;
            fight.StepSeconds += c.Dt;
            switch (fight.Step)
            {
                case BossStep.Asleep:
                    TryWake(c, boss, target);
                    break;
                case BossStep.Approach:
                    Touch(c, boss);
                    Approach(c, boss, target);
                    break;
                case BossStep.Announce:
                    Touch(c, boss);
                    Announce(c, boss, target);
                    break;
                case BossStep.Execute:
                    Execute(c, boss, target);
                    break;
                default:
                    if (fight.StepLeft <= 0f)
                    {
                        Enter(fight, BossStep.Approach, boss.Boss.ApproachSeconds);
                    }

                    break;
            }
        }

        /// <summary>Betäubt oder ohne Ziel: Der laufende Angriff fällt aus, danach erholt er sich.</summary>
        public static void Interrupt(FloorContext c, Npc npc)
        {
            if (!npc.IsBoss || npc.BossFight.Step != BossStep.Announce && npc.BossFight.Step != BossStep.Execute)
            {
                return;
            }

            AttackDirector.CancelAll(c, npc.Id);
            Enter(npc.BossFight, BossStep.Recover, c.Tuning.Calm.MinBossRecoverySeconds);
        }

        /// <summary>Wer in ihn hineinrollt, wird sofort beantwortet, auch in der Erholung, aber mit der üblichen Ansage.</summary>
        private static bool TryAnswerRoll(FloorContext c, Npc boss, Player target)
        {
            BossState fight = boss.BossFight;
            if (!fight.IsAnswerDue || fight.Step != BossStep.Approach && fight.Step != BossStep.Recover)
            {
                return false;
            }

            fight.IsAnswerDue = false;
            int place = BossChoice.AnswerPlace(c, boss);
            if (place < 0)
            {
                return false;
            }

            c.Emit(new SimEvent(SimEventKind.Sound, boss.Id, pos: boss.Pos, amount: 1f, key: boss.Boss.RoarSound));
            c.Notice(AnswerNotice);
            Begin(c, boss, target, place);
            return true;
        }

        private static void Enter(BossState fight, BossStep step, float seconds)
        {
            fight.Step = step;
            fight.StepLeft = seconds;
            fight.StepSeconds = 0f;
        }

        private static void TryWake(FloorContext c, Npc boss, Player target)
        {
            bool isNear = Vec2.Distance(boss.Pos, target.Pos) <= boss.Boss.WakePx && LineOfSight.IsClear(c.Floor, boss.Pos, target.Pos);
            if (!isNear && boss.SecondsSinceHurt > 1f)
            {
                return;
            }

            boss.Brain.Mood = NpcMood.Combat;
            Enter(boss.BossFight, BossStep.Approach, boss.Boss.FirstAttackSeconds);
            c.Emit(new SimEvent(SimEventKind.BossAwake, boss.Id, pos: boss.Pos));
            c.Emit(new SimEvent(SimEventKind.Sound, boss.Id, pos: boss.Pos, amount: 1f, key: boss.Boss.RoarSound));
        }

        private static void Approach(FloorContext c, Npc boss, Player target)
        {
            BossState fight = boss.BossFight;
            UpdatePhase(c, boss);
            if (BossSummons.TrySummon(c, boss, target))
            {
                fight.StepLeft = MathF.Max(fight.StepLeft, c.Tuning.Behavior.BossSummonPauseSeconds);
                return;
            }

            CombatMoves.Face(boss, target.Pos);
            float distance = Vec2.Distance(boss.Pos, target.Pos);
            if (distance > boss.Boss.ApproachUntilPx)
            {
                CombatMoves.WalkTo(c, boss, target.Pos, 1f);
                BossBreaker.Break(c, boss, boss.Brain.WantedVelocity.Normalized);
            }

            if (fight.StepLeft > 0f)
            {
                return;
            }

            int choice = BossChoice.Pick(c, boss, target);
            if (choice < 0)
            {
                fight.StepLeft = c.Tuning.Behavior.BossRethinkSeconds;
                return;
            }

            Begin(c, boss, target, choice);
        }

        private static void UpdatePhase(FloorContext c, Npc boss)
        {
            BossState fight = boss.BossFight;
            while (fight.Phase + 1 < boss.Boss.Phases.Count
                && boss.HealthFraction <= boss.Boss.Phases[fight.Phase + 1].FromHealthFraction)
            {
                fight.Phase++;
                fight.LastAttack = "";
                BossPhaseDef phase = boss.Boss.Phases[fight.Phase];
                c.Emit(new SimEvent(SimEventKind.BossPhase, boss.Id, pos: boss.Pos, amount: fight.Phase + 1, key: phase.Notice));
            }
        }

        private static void Begin(FloorContext c, Npc boss, Player target, int choice)
        {
            BossState fight = boss.BossFight;
            BossAttack attack = BossChoice.AttackAt(c, boss, choice);
            fight.Attack = choice;
            fight.LastAttack = BossChoice.SpecAt(boss, choice).TypeName;
            Enter(fight, BossStep.Announce, attack.AnnounceSeconds);
            AttackDirector.SilenceOthers(c, boss.Id);
            AttackDirector.Release(c, boss.Id);
            AttackDirector.TryRequest(c, boss.Id, target.Id, AttackRightKind.Ranged, c.Tuning.Behavior.BossRightMaxSeconds);
            attack.Announce(c, boss, target);
        }

        private static void Announce(FloorContext c, Npc boss, Player target)
        {
            BossState fight = boss.BossFight;
            BossAttack attack = BossChoice.AttackAt(c, boss, fight.Attack);
            AttackPlan plan = boss.Brain.Plan;
            if (plan != null && !plan.IsLocked)
            {
                AttackDirector.Aim(plan, boss.Pos, attack.AimDirection(boss, CombatMoves.Face(boss, target.Pos)));
            }

            if (plan == null ? fight.StepLeft > 0f : !plan.IsDue)
            {
                return;
            }

            Enter(fight, BossStep.Execute, 0f);
            fight.AttackCounter = 0;
            fight.AttackTimer = 0f;
            fight.AttackDirection = plan == null ? boss.Facing : plan.Direction;
            Execute(c, boss, target);
        }

        private static void Execute(FloorContext c, Npc boss, Player target)
        {
            BossState fight = boss.BossFight;
            BossAttack attack = BossChoice.AttackAt(c, boss, fight.Attack);
            if (!attack.Step(c, boss))
            {
                return;
            }

            AttackDirector.Finish(c, boss.Id);
            AttackDirector.Release(c, boss.Id);
            int next = BossChoice.Find(c, boss, attack.FollowUp(boss));
            if (next >= 0 && target.IsStanding)
            {
                Begin(c, boss, target, next);
                return;
            }

            Enter(fight, BossStep.Recover, MathF.Max(attack.RecoverySeconds(boss), c.Tuning.Calm.MinBossRecoverySeconds));
        }

        /// <summary>Berührung schadet im Takt; in der Erholung nie, damit man ihn dann im Nahkampf angehen kann.</summary>
        private static void Touch(FloorContext c, Npc boss)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                int place = (int)player.Brother;
                if (player.IsStanding && boss.BossFight.TouchPauseLeft[place] <= 0f
                    && Vec2.Distance(player.Pos, boss.Pos) <= boss.Radius + player.Radius)
                {
                    boss.BossFight.TouchPauseLeft[place] = boss.Boss.TouchPauseSeconds;
                    BossHits.Strike(c, boss, player, boss.Boss.TouchDamage, DamageType.Blunt, 0f);
                }
            }
        }

        private static Player FindTarget(FloorContext c, Npc boss)
        {
            Player best = null;
            float bestDistance = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                float distance = Vec2.Distance(player.Pos, boss.Pos);
                if (player.IsStanding && distance < bestDistance)
                {
                    best = player;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
