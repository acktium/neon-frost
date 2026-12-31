using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt Figuren auf die Treffer dieses Schritts reagieren und räumt dann jeden Toten genau einmal ab: Dauerwirkungen,
    /// Beute, Statistik, Helfer eines Bosses, dann die Marke zum Entfernen. Das Ereignis Death hat DamageService schon gemeldet.
    /// </summary>
    internal static class DeathSystem
    {
        internal static void Step(FloorContext c)
        {
            BrainReactions.Step(c);
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsBoss && npc.Health <= 0f && !npc.Removed)
                {
                    DropHelpers(c, npc);
                }
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Removed || npc.Health > 0f)
                {
                    continue;
                }

                bool isBurntOut = AllyMoves.IsBurntOut(npc);
                if (!isBurntOut)
                {
                    PassiveService.AfterDeath(c, npc);
                }

                Npc boss = c.Floor.FindNpc(npc.Brain.BossId);
                bool isWithBoss = npc.Brain.BossId != 0 && (boss == null || boss.Health <= 0f);
                if (!isWithBoss && !isBurntOut)
                {
                    LootService.DropFrom(c, npc);
                }

                if (npc.IsBoss)
                {
                    ReviveSystem.RestoreChip(c);
                }

                // Ob es ein Verbrechen war, hat BrainReactions schon beurteilt.
                RunCounters.AfterDeath(c, npc);
                StreetMedics.Remember(c, npc);
                npc.Removed = true;
                ReportEndOfGuard(c, npc, boss);
            }
        }

        /// <summary>Mit dem Boss fallen alle, die er gerufen hat; sie hinterlassen dann nichts mehr.</summary>
        private static void DropHelpers(FloorContext c, Npc boss)
        {
            foreach (Npc helper in c.Floor.NpcList)
            {
                if (helper.Brain.BossId == boss.Id && helper.IsStanding)
                {
                    DamageService.Apply(c, helper, new HitRequest
                    {
                        Damage = HitRequest.Overkill,
                        Side = SourceSide.World,
                        Type = DamageType.Energy,
                        Flags = Api.HitFlags.OverTime,
                        Pos = helper.Pos
                    });
                }
            }
        }

        private static void ReportEndOfGuard(FloorContext c, Npc npc, Npc boss)
        {
            if (npc.Brain.BossGuardFactor >= 1f || boss == null || !boss.IsStanding || boss.BossFight.SummonsDone == 0
                || BossGuard.DamageTakenFactor(c, boss) < 1f)
            {
                return;
            }

            string notice = boss.Boss.Summons[boss.BossFight.SummonsDone - 1].EndNotice;
            if (notice.Length > 0)
            {
                c.Notice(notice, importance: 2);
            }
        }
    }
}
