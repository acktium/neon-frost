using System.Linq;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NUnit.Framework;
using Check = NUnit.Framework.Assert;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft alle Ruhegrenzen (W-10) für einen Augenblick: Rechte, Ansagen, Kugeltempo, Vorrang eines Bossangriffs.</summary>
    internal static class CalmCheck
    {
        /// <summary>Gibt die Zahl der fliegenden Gegnerkugeln zurück.</summary>
        public static int All(FloorContext c)
        {
            FloorState floor = c.Floor;
            CalmTuning calm = c.Tuning.Calm;
            int place = floor.Number - 1;
            int shooters = 0;
            foreach (Player player in floor.Players)
            {
                int ranged = AttackDirector.Count(floor, AttackRightKind.Ranged, player.Id);
                shooters += ranged;
                Check.That(ranged, Is.LessThanOrEqualTo(calm.ShootersPerBrotherByFloor[place]), "Schützen je Bruder");
                Check.That(AttackDirector.Count(floor, AttackRightKind.Melee, player.Id),
                    Is.LessThanOrEqualTo(calm.BrawlersPerBrotherByFloor[place]), "Nahkämpfer je Bruder");
                Check.That(floor.Npcs.Count(npc => npc.Brain.Plan != null && npc.Brain.Plan.Kind == AttackRightKind.Melee
                    && npc.Brain.Plan.TargetId == player.Id), Is.LessThanOrEqualTo(1), "Nahkampf-Ansagen je Ziel");
            }

            Check.That(shooters, Is.LessThanOrEqualTo(calm.ShootersTotalByFloor[place]), "Schützen zusammen");
            foreach (Npc npc in floor.Npcs)
            {
                CheckAnnouncement(c, npc);
            }

            return CountBullets(floor, calm);
        }

        private static void CheckAnnouncement(FloorContext c, Npc npc)
        {
            AttackPlan plan = npc.Brain.Plan;
            if (plan == null)
            {
                return;
            }

            Check.That(AttackDirector.HasRight(c.Floor, npc.Id), Is.True, npc.Kind + " sagt ohne Recht an.");
            Check.That(plan.WindupTotal, Is.GreaterThanOrEqualTo(AttackDirector.ShortestWindup(c, npc.Id, plan.Kind)));
            Npc boss = c.Floor.Npcs.FirstOrDefault(other => other.IsBoss);
            if (boss != null && npc != boss)
            {
                Check.That(boss.BossFight.Step, Is.Not.EqualTo(BossStep.Announce).And.Not.EqualTo(BossStep.Execute),
                    npc.Kind + " greift während eines Bossangriffs an.");
            }
        }

        private static int CountBullets(FloorState floor, CalmTuning calm)
        {
            int count = 0;
            foreach (Projectile projectile in floor.Projectiles.Where(projectile => projectile.State.Side == SourceSide.Npc))
            {
                count++;
                Check.That(projectile.Velocity.Length, Is.LessThanOrEqualTo(calm.MaxProjectileSpeedPxPerSecond + 0.5f), "Kugeltempo");
            }

            return count;
        }
    }
}
