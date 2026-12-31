using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Ruft Helfer, sobald das Leben des Bosses unter eine Schwelle fällt: nur zwischen zwei Angriffen und nie mehr als
    /// maxBossHelpers lebende. Sie stehen nach der Ankunft erst still.
    /// </summary>
    internal static class BossSummons
    {
        /// <summary>Wahr, wenn in diesem Schritt gerufen wurde; der Boss wartet dann einen Moment.</summary>
        public static bool TrySummon(FloorContext c, Npc boss, Player target)
        {
            BossState fight = boss.BossFight;
            if (fight.SummonsDone >= boss.Boss.Summons.Count
                || boss.HealthFraction > boss.Boss.Summons[fight.SummonsDone].AtHealthFraction)
            {
                return false;
            }

            BossSummonDef summon = boss.Boss.Summons[fight.SummonsDone];
            fight.SummonsDone++;
            GiveGuardDuty(c, boss, summon);
            int wanted = c.Run.IsSolo ? summon.CountSolo : summon.CountCoop;
            int count = System.Math.Min(wanted, c.Tuning.Calm.MaxBossHelpers - BossGuard.CountHelpers(c.Floor, boss.Id));
            for (int i = 0; i < count; i++)
            {
                Spawn(c, boss, target, summon, i);
            }

            return true;
        }

        private static void Spawn(FloorContext c, Npc boss, Player target, BossSummonDef summon, int number)
        {
            EnemyTuning tuning = c.Tuning.Enemies;
            float minPx = tuning.SummonMinPx;
            float maxPx = tuning.SummonMaxPx;
            if (!SpawnSpots.TryFind(c, boss.Pos, minPx, maxPx, tuning.SummonBrotherMinPx, out Vec2 spot, hidden: false)
                && !SpawnSpots.TryFind(c, boss.Pos, minPx, maxPx, tuning.SummonBrotherCloseMinPx, out spot, hidden: false))
            {
                return;
            }

            Npc helper = Spawner.Spawn(c, summon.Enemies[number % summon.Enemies.Count], new NpcOrigin(spot, SpawnRole.None));
            float health = helper.MaxHealth * summon.HealthFactor;
            HealService.Initialize(helper, health, health);
            helper.Brain.BossId = boss.Id;
            // Straßengangster stünden sonst gegen Konzernfiguren, also gegen den Boss und die anderen Helfer.
            helper.Faction = boss.Faction;
            helper.Brain.BossGuardFactor = summon.BossDamageTakenFactor;
            // Ohne beides gäben Konzernfiguren unterhalb der späten Ebenen nach ein paar Sekunden auf.
            helper.Brain.IsAlerted = true;
            helper.Brain.IsProvoked = true;
            CombatMoves.EnterCombat(c, helper, target);
            float asleep = summon.StunSeconds + number * c.Tuning.Behavior.BossHelperWakeStepSeconds;
            StatusService.Start(c, helper, StatusKind.Stunned, asleep, boss.Id, SourceSide.World);
        }

        /// <summary>Schützen die neuen Helfer den Boss, tun das auch die schon lebenden; sonst wäre die Meldung falsch.</summary>
        private static void GiveGuardDuty(FloorContext c, Npc boss, BossSummonDef summon)
        {
            foreach (Npc helper in c.Floor.NpcList)
            {
                if (helper.Brain.BossId == boss.Id && helper.IsStanding)
                {
                    helper.Brain.BossGuardFactor = MathF.Min(helper.Brain.BossGuardFactor, summon.BossDamageTakenFactor);
                }
            }
        }
    }
}
