using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Vertrag für jede Figurenart aus Content/enemies: Sie lebt, tut, was ihr Verhalten verspricht, und stirbt einmal.</summary>
    public sealed class EveryEnemyTests
    {
        private const int LastFloor = 10;

        [Test]
        public void EveryKindHasAProgrammedBrainAndAttack()
        {
            foreach (EnemyDef enemy in TestContent.Real.Enemies.All)
            {
                Assert.That(TestContent.Blocks.Brain(enemy.Id), Is.Not.Null, enemy.Id);
                if (enemy.Attack != null)
                {
                    Assert.That(TestContent.Blocks.Weapon(enemy.Attack.Weapon).Attack, Is.Not.Null, enemy.Id);
                }
            }
        }

        [Test]
        public void EveryFighterNoticesAnnouncesAttacksAndHurts()
        {
            foreach (EnemyDef enemy in TestContent.Real.Enemies.All.Where(IsFighter))
            {
                // Jede Seite bekommt ihren Anlass: Sperrbereich für den Konzern, Fahndung für Polizei und Gangs.
                var arena = new EnemyArena(LastFloor, isRestricted: enemy.Faction == Faction.Corp);
                Npc npc = arena.Spawn(enemy.Id, new Vec2(170f, 0f));
                arena.World.Context.Run.Wanted.Stars = enemy.Faction == Faction.Law || enemy.Faction == Faction.Gang ? 1 : 0;
                arena.World.Context.Run.Wanted.ChaseLeft = 60f;
                if (enemy.Faction == Faction.Civil)
                {
                    arena.Strike(npc, 1f);
                }

                arena.Fight(8f, () => arena.World.CountEvents(SimEventKind.Spotted) > 0);
                Assert.That(arena.World.CountEvents(SimEventKind.Spotted), Is.EqualTo(1), enemy.Id + " bemerkt niemanden.");
                Assert.That(arena.CountWindups, Is.EqualTo(0), enemy.Id + " greift ohne Schreckmoment an.");
                arena.Fight(12f, () => arena.World.Events.Any(happened => happened.Kind == SimEventKind.Hit && happened.SourceId == npc.Id
                    && happened.TargetId == arena.Big.Id));
                int announced = arena.CountWindups;
                Assert.That(announced, Is.GreaterThan(0), enemy.Id + " sagt nichts an.");
                Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.Hit && happened.SourceId == npc.Id), Is.True,
                    enemy.Id + " trifft einen stehenden Bruder nie.");
            }
        }

        [Test]
        public void EveryKindDiesExactlyOnceAndIsGone()
        {
            foreach (EnemyDef enemy in TestContent.Real.Enemies.All)
            {
                var arena = new EnemyArena();
                Npc npc = arena.Spawn(enemy.Id, new Vec2(170f, 0f));
                arena.Strike(npc, 100000f);
                arena.Strike(npc, 100000f);
                Assert.That(arena.World.CountEvents(SimEventKind.Death), Is.EqualTo(1), enemy.Id);
                Assert.That(arena.Floor.FindNpc(npc.Id), Is.Null, enemy.Id);
                Assert.That(arena.World.Context.Run.Statistics.Kills, Is.EqualTo(1), enemy.Id);
                Assert.That(arena.Floor.Director.Rights, Is.Empty, enemy.Id);
            }
        }

        [Test]
        public void EveryFighterLeavesLootSoonerOrLater()
        {
            foreach (EnemyDef enemy in TestContent.Real.Enemies.All.Where(IsFighter))
            {
                var arena = new EnemyArena();
                for (int i = 0; i < 30; i++)
                {
                    Npc npc = arena.Spawn(enemy.Id, new Vec2(170f, 0f));
                    arena.Strike(npc, 100000f);
                }

                Assert.That(arena.World.CountEvents(SimEventKind.Death), Is.EqualTo(30));
                Assert.That(arena.World.CountEvents(SimEventKind.LootDropped), Is.GreaterThan(5), enemy.Id);
            }
        }

        [Test]
        public void BystandersNeverAttackAndRunFromViolence()
        {
            // Eine gefesselte Geisel kann nicht weglaufen; sie prüft ein eigener Test.
            foreach (EnemyDef enemy in TestContent.Real.Enemies.All.Where(enemy => !IsFighter(enemy) && enemy.Brain.TypeName != "captive"))
            {
                var arena = new EnemyArena(LastFloor);
                Npc npc = arena.Spawn(enemy.Id, new Vec2(170f, 0f));
                arena.Fight(3f);
                Assert.That(arena.CountWindups, Is.EqualTo(0), enemy.Id);
                float before = Vec2.Distance(npc.Pos, arena.Big.Pos);
                arena.Strike(npc, 1f);
                Assert.That(npc.Brain.Mood, Is.EqualTo(NpcMood.Flee), enemy.Id);
                arena.Fight(2f);
                Assert.That(Vec2.Distance(npc.Pos, arena.Big.Pos), Is.GreaterThan(before + 40f), enemy.Id);
                Assert.That(arena.CountWindups, Is.EqualTo(0), enemy.Id);
            }
        }

        [Test]
        public void ACaptiveStaysUntilFreedAndThenLeavesThroughTheElevator()
        {
            var world = new TestWorld("##############", "#A..........E#", "#............#", "##############");
            string kind = TestContent.Real.Enemies.All.First(enemy => enemy.Brain.TypeName == "captive").Id;
            Npc npc = Spawner.Spawn(world.Context, kind, new NpcOrigin(world.Big.Pos + new Vec2(120f, 0f)));
            world.Step(120);
            Assert.That(npc.Pos, Is.EqualTo(npc.Origin.Home));
            npc.Brain.IsServed = true;
            Assert.That(world.StepUntil(() => world.Floor.FindNpc(npc.Id) == null, 10f), Is.True);
            Assert.That(world.CountEvents(SimEventKind.Death), Is.EqualTo(0));
        }

        [Test]
        public void EnemyBulletsAndPausesInTheContentKeepTheCalm()
        {
            foreach (EnemyDef enemy in TestContent.Real.Enemies.All.Where(enemy => enemy.Attack != null))
            {
                Assert.That(enemy.Attack.PauseMinSeconds,
                    Is.GreaterThanOrEqualTo(TestContent.Real.Tuning.Calm.MinAttackPauseSeconds), enemy.Id);
                Assert.That(enemy.SpeedPxPerSecond, Is.LessThanOrEqualTo(TestContent.Real.Tuning.Calm.MaxSpeedPxPerSecond), enemy.Id);
            }
        }

        private static bool IsFighter(EnemyDef enemy)
        {
            return TestContent.Blocks.Brain(enemy.Id) is Brain brain && brain.IsFighter && brain.FightsBack;
        }
    }
}
