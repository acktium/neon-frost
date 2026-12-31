using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft W-10 im dichten Kampf: Alle Grenzen halten in jedem Schritt, und trotzdem wird gekämpft.</summary>
    public sealed class CalmTests
    {
        // Höchstzahl gleichzeitiger Gegnerkugeln; mehr als das wäre ein Kugelhagel, egal wie langsam er fliegt.
        private const int MostBulletsAllowed = 12;

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        public void AMinuteAgainstEveryoneStaysReadable(int floor)
        {
            // Wer wann an die Reihe kommt, schwankt je Startzahl um mehrere Leute; darum zählt der Schnitt aus dreien.
            const int seeds = 3;
            int attackers = 0;
            for (int i = 0; i < seeds; i++)
            {
                attackers += CountAttackersInAMinute(floor, (ulong)(floor + i));
            }

            Assert.That(attackers, Is.GreaterThan(5 * seeds), "Das Recht wandert.");
        }

        private static int CountAttackersInAMinute(int floor, ulong seed)
        {
            var arena = new EnemyArena(floor, seed: seed);
            string[] kinds = TestContent.Real.Enemies.All.Where(enemy => enemy.Attack != null
                && (enemy.Faction == Faction.Corp || enemy.Faction == Faction.Gang || enemy.Faction == Faction.Psycho))
                .Select(enemy => enemy.Id).ToArray();
            var crowd = new List<Npc>();
            for (int i = 0; i < 12; i++)
            {
                Vec2 offset = Vec2.FromAngle(i * MathUtil.TwoPi / 12f, 260f + i % 3 * 40f);
                Npc npc = arena.Spawn(kinds[(i + floor) % kinds.Length], offset, i == 0 ? SpawnRole.Psycho : SpawnRole.None);
                npc.Faction = Faction.Corp;
                npc.Brain.IsProvoked = true;
                crowd.Add(npc);
            }

            arena.Fight(60f, input: i => Inputs.Walk(Vec2.FromAngle(i / 40f)));
            Assert.That(arena.CountWindups, Is.GreaterThan(20), "Niemand kämpft.");
            Assert.That(arena.MostBullets, Is.LessThanOrEqualTo(MostBulletsAllowed));
            return crowd.Count(npc => arena.World.Events.Any(happened => happened.Kind == SimEventKind.WindupStarted
                && happened.SourceId == npc.Id));
        }

        [Test]
        public void StunDeathAndLosingTheTargetFreeTheRightAtOnce()
        {
            foreach (int way in new[] { 0, 1, 2 })
            {
                var arena = new EnemyArena(3);
                Npc npc = arena.Spawn("gunner", new Vec2(200f, 0f));
                arena.World.MakeFight(npc, arena.Big);
                Assert.That(arena.World.StepUntil(() => npc.Brain.Plan != null, 5f), Is.True);
                switch (way)
                {
                    case 0:
                        StatusService.Start(arena.World.Context, npc, StatusKind.Stunned, 1f, arena.Big.Id, SourceSide.Brother);
                        break;
                    case 1:
                        arena.World.Hit(npc, 100000f);
                        break;
                    default:
                        arena.World.Hit(arena.Big, 100000f);
                        break;
                }

                Assert.That(arena.Floor.Director.Rights, Is.Empty);
                Assert.That(npc.Brain.Plan, Is.Null);
            }
        }

        [Test]
        public void AFlinchDelaysTheStrikeAndDoesNotCancelIt()
        {
            var arena = new EnemyArena(3);
            Npc npc = arena.Spawn("gunner", new Vec2(200f, 0f));
            arena.World.MakeFight(npc, arena.Big);
            Assert.That(arena.World.StepUntil(() => npc.Brain.Plan != null, 5f), Is.True);
            AttackPlan plan = npc.Brain.Plan;
            arena.Strike(npc, 5f);
            float left = plan.WindupLeft;
            arena.World.Step(1);
            Assert.That(npc.Status.FlinchLeft, Is.GreaterThan(0f));
            Assert.That(npc.Brain.Plan, Is.SameAs(plan));
            Assert.That(plan.WindupLeft, Is.EqualTo(left));
            Assert.That(arena.World.StepUntil(() => arena.World.CountEvents(SimEventKind.Shot) > 0, 2f), Is.True);
        }
    }
}
