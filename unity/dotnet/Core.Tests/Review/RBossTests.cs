using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Enemies;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Prüft jeden Boss auf jeder seiner Karten vom Erwachen bis zum Tod: Takt, Phasen, Ruhegrenzen, offener Aufzug.</summary>
    [Parallelizable(ParallelScope.All)]
    public sealed class RBossTests
    {
        private const int FightSeconds = 100;
        private const int LongestStepSeconds = 20;

        public static IEnumerable<string> Levels => TestContent.Real.Levels.All
            .Where(level => level.Spawns.Any(spawn => TestContent.Real.Bosses.Contains(spawn.Kind))).Select(level => level.Id);

        [TestCaseSource(nameof(Levels))]
        public void EveryBossFightRunsFromTheFirstRoarToTheOpenElevator(string level)
        {
            var session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner",
                startFloor: TestContent.Real.Levels[level].Floor, level: level));
            FloorContext c = session.Context;
            Npc boss = c.Floor.Npcs.First(npc => npc.IsBoss);
            BossDef def = boss.Boss;
            var invariants = new RInvariants();
            var phases = new HashSet<int>();
            var attacks = new HashSet<string>();
            BossStep last = boss.BossFight.Step;
            float stepSeconds = 0f;
            Vec2 around = boss.Pos;
            for (int tick = 0; tick < FightSeconds * 3 * Sim.TickRate && boss.Health > 0f; tick++)
            {
                Support(c, boss, around, tick);
                session.Step(new TickInput(Fight(c, 0, boss, tick), Fight(c, 1, boss, tick)));
                Assert.That(invariants.Find(c), Is.Empty, level + " Schritt " + tick);
                CalmCheck.All(c);
                phases.Add(boss.BossFight.Phase);
                attacks.Add(boss.BossFight.LastAttack);
                stepSeconds = boss.BossFight.Step == last ? stepSeconds + Sim.Dt : 0f;
                last = boss.BossFight.Step;
                Assert.That(stepSeconds, Is.LessThan(LongestStepSeconds), level + ": hängt in " + last + " bei " + boss.Pos);
            }

            TestContext.WriteLine(level + " " + boss.Kind + " Angriffe: " + string.Join(", ", attacks.Where(name => name != "")));
            Assert.That(boss.Health, Is.LessThanOrEqualTo(0f), "Der Boss fiel nicht.");
            Assert.That(phases.Count, Is.EqualTo(def.Phases.Count), "Nicht jede Phase kam vor.");
            for (int i = 0; i < 600; i++)
            {
                Support(c, null, around, i);
                session.Step(default);
            }

            Assert.That(c.Floor.Npcs.Any(npc => npc.IsBoss), Is.False);
            Assert.That(c.Floor.Objectives.Any(objective => objective.TargetList.Contains(boss.Id) && !objective.IsResolved), Is.False);
            Assert.That(c.Floor.Elevator.IsOpen,
                Is.EqualTo(c.Floor.Objectives.All(objective => objective.IsResolved || objective.Def.IsSide)));
        }

        // Hält die Brüder im Kampf und lässt den Boss in fester Zeit sterben, unabhängig von der Balance.
        private static void Support(FloorContext c, Npc boss, Vec2 around, int tick)
        {
            foreach (Player player in c.Floor.Players)
            {
                if (tick == 0)
                {
                    float side = player.Brother == BrotherId.Big ? -170f : 170f;
                    Assert.That(FreeSpot.TryFind(c.Floor, around + new Vec2(side, 60f), 14f, out Vec2 spot), Is.True);
                    MotionService.Teleport(player, spot);
                }

                if (player.IsDowned && tick % 180 == 0)
                {
                    HealService.Revive(c, player, 1f, 0f, 0, "revive");
                }
            }

            if (boss != null && tick % Sim.TickRate == 0 && tick > 0 && boss.IsStanding)
            {
                DamageService.Apply(c, boss, new HitRequest { Damage = boss.MaxHealth / FightSeconds, Side = SourceSide.Brother,
                    SourceId = c.Floor.PlayerList[0].Id, Pos = boss.Pos, Flags = HitFlags.OverTime });
            }
        }

        private static PlayerCommand Fight(FloorContext c, int brother, Npc boss, int tick)
        {
            Player player = c.Floor.PlayerOf((BrotherId)brother);
            Vec2 toBoss = boss.Pos - player.Pos;
            Vec2 ahead = toBoss.LengthSquared > 0f ? toBoss.Normalized : Vec2.Right;
            Vec2 move = ahead.Perpendicular * (tick / 200 % 2 == 0 ? 1f : -1f) + ahead * (toBoss.Length > 260f ? 1f : -0.3f);
            Buttons pressed = tick % 90 == 0 ? Buttons.Dodge : tick % 9 == 0 ? Buttons.Fire : Buttons.None;
            return Inputs.AimAt(boss.Pos, Buttons.Fire, pressed, move);
        }
    }
}
