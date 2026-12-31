using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Brains.BossAttacks;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft beide Bosse: jede Phase, jeder Angriff mit Ansage und Recht, Erholung, Helfer, Berührung, Tod.</summary>
    public sealed class BossTests
    {
        [TestCase("krampus", 6)]
        [TestCase("nikolaus", 10)]
        public void EveryPhaseIsReachedAndEveryAttackComesAnnounced(string kind, int floor)
        {
            var arena = new EnemyArena(floor);
            Npc boss = arena.Spawn(kind, new Vec2(260f, 0f));
            for (int phase = 0; phase < boss.Boss.Phases.Count; phase++)
            {
                HealService.Initialize(boss, boss.MaxHealth * (boss.Boss.Phases[phase].FromHealthFraction - 0.02f), boss.MaxHealth);
                Assert.That(CollectAttacks(arena, boss, 150f),
                    Is.EquivalentTo(boss.Boss.Phases[phase].Attacks.Select(attack => attack.TypeName)));
                Assert.That(boss.BossFight.Phase, Is.EqualTo(phase));
            }

            Assert.That(arena.World.CountEvents(SimEventKind.BossAwake), Is.EqualTo(1));
            Assert.That(arena.World.CountEvents(SimEventKind.BossPhase), Is.EqualTo(boss.Boss.Phases.Count - 1));
            Assert.That(boss.BossFight.SummonsDone, Is.EqualTo(boss.Boss.Summons.Count));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void TheLastBossNeverFillsTheAir(int phase)
        {
            const int most = 15;
            var arena = new EnemyArena(10);
            Npc boss = arena.Spawn("nikolaus", new Vec2(260f, 0f));
            HealService.Initialize(boss, boss.MaxHealth * (boss.Boss.Phases[phase].FromHealthFraction - 0.02f), boss.MaxHealth);
            CollectAttacks(arena, boss, 120f);
            Assert.That(boss.BossFight.Phase, Is.EqualTo(phase));
            Assert.That(arena.MostBullets, Is.InRange(8, most));
        }

        /// <summary>Spielt weiter und sammelt alle Angriffe; prüft dabei Ansage, Recht, Abwechslung und Erholung.</summary>
        private static HashSet<string> CollectAttacks(EnemyArena arena, Npc boss, float seconds)
        {
            var seen = new HashSet<string>();
            BossStep before = boss.BossFight.Step;
            BossStep lastStep = before;
            string lastAttack = "";
            float shortest = arena.Calm.MinBossRecoverySeconds;
            for (int i = 0; i < seconds * Sim.TickRate; i++)
            {
                int windups = arena.CountWindups;
                if (boss.BossFight.Step == BossStep.Recover && before != BossStep.Recover)
                {
                    // Mal nah, mal fern: Manche Angriffe gibt es nur in einer bestimmten Entfernung.
                    MotionService.Teleport(boss, arena.Big.Pos + new Vec2(arena.CountWindups % 2 == 0 ? 330f : 150f, 0f));
                }

                arena.Fight(1f / Sim.TickRate, input: null);
                before = lastStep;
                BossStep now = boss.BossFight.Step;
                if (now == BossStep.Announce && boss.BossFight.StepSeconds <= 0f)
                {
                    Assert.That(arena.CountWindups, Is.GreaterThan(windups), "Ansage ohne Zeichen");
                    Assert.That(AttackDirector.HasRight(arena.Floor, boss.Id), Is.True, "Ansage ohne Recht");
                    bool mayRepeat = BossChoice.AttackAt(arena.World.Context, boss, boss.BossFight.Attack).MayRepeat;
                    Assert.That(mayRepeat || boss.BossFight.LastAttack != lastAttack, Is.True, "zweimal derselbe Angriff");
                    lastAttack = boss.BossFight.LastAttack;
                    seen.Add(lastAttack);
                }

                Assert.That(now == BossStep.Execute && before == BossStep.Approach, Is.False, "Angriff ohne Ansage");
                if (now == BossStep.Recover && before != BossStep.Recover)
                {
                    Assert.That(boss.BossFight.StepLeft, Is.GreaterThanOrEqualTo(shortest));
                    Assert.That(AttackDirector.HasRight(arena.Floor, boss.Id), Is.False, "Recht nach dem Angriff behalten");
                }

                lastStep = now;
            }

            return seen;
        }

        [TestCase("krampus", 6)]
        [TestCase("nikolaus", 10)]
        public void TheBossDiesOnceTakesHisHelpersAlongAndLeavesLoot(string kind, int floor)
        {
            var arena = new EnemyArena(floor);
            Npc boss = arena.Spawn(kind, new Vec2(260f, 0f));
            HealService.Initialize(boss, boss.MaxHealth * 0.45f, boss.MaxHealth);
            arena.Fight(20f, () => BossGuard.CountHelpers(arena.Floor, boss.Id) > 0);
            int helpers = BossGuard.CountHelpers(arena.Floor, boss.Id);
            Assert.That(helpers, Is.InRange(1, arena.Calm.MaxBossHelpers));
            arena.Strike(boss, 1000000f);
            arena.World.Step(3);
            Assert.That(arena.Floor.Npcs, Is.Empty);
            Assert.That(arena.World.Events.Count(happened => happened.Kind == SimEventKind.Death && happened.TargetId == boss.Id),
                Is.EqualTo(1));
            Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.LootDropped
                && happened.Key == PickupKeys.Credits), Is.True);
            Assert.That(arena.Floor.Director.Rights, Is.Empty);
        }

        [Test]
        public void HelpersNeverExceedTheLimitAndShieldTheBossWhileTheyLive()
        {
            var arena = new EnemyArena(10);
            Npc boss = arena.Spawn("nikolaus", new Vec2(260f, 0f));
            HealService.Initialize(boss, boss.MaxHealth * 0.2f, boss.MaxHealth);
            BossSummonDef guard = boss.Boss.Summons.Last();
            arena.Fight(40f, () => boss.BossFight.SummonsDone == boss.Boss.Summons.Count);
            arena.World.Step(2);
            Assert.That(BossGuard.CountHelpers(arena.Floor, boss.Id), Is.InRange(1, arena.Calm.MaxBossHelpers));
            Assert.That(BossGuard.DamageTakenFactor(arena.World.Context, boss), Is.EqualTo(guard.BossDamageTakenFactor));
            float guarded = LossOf(arena, boss);
            foreach (Npc helper in arena.Floor.Npcs.Where(npc => npc.Brain.BossId == boss.Id).ToList())
            {
                arena.Strike(helper, 1000000f);
            }

            arena.World.Step(2);
            Assert.That(guarded, Is.EqualTo(LossOf(arena, boss) * guard.BossDamageTakenFactor).Within(0.5f));
            Assert.That(arena.World.Events.Any(happened => happened.Kind == SimEventKind.Notice && happened.Key == guard.EndNotice),
                Is.True);
        }

        [Test]
        public void ChargeHitsOnTheAnnouncedLineAndSpareWhoStepsAside()
        {
            foreach (bool leaves in new[] { false, true })
            {
                var arena = new EnemyArena(6, isCoop: false);
                Npc boss = arena.Spawn("krampus", new Vec2(230f, 0f));
                StartAttack(arena, boss, "charge");
                AttackPlan plan = boss.Brain.Plan;
                Assert.That(arena.World.StepUntil(() => plan.IsLocked, 2f), Is.True);
                Assert.That(plan.WindupLeft, Is.GreaterThan(0f));
                Vec2 aside = new Vec2(0f, plan.HalfWidthPx + arena.Big.Radius + 5f);
                MotionService.Teleport(arena.Big, arena.Big.Pos + (leaves ? aside : Vec2.Zero));
                Assert.That(arena.World.StepUntil(() => boss.BossFight.Step == BossStep.Recover, 3f), Is.True);
                Assert.That(HitsBy(arena, boss), Is.EqualTo(leaves ? 0 : 1));
            }
        }

        [Test]
        public void AChargeIntoTheWallStunsTheBossLonger()
        {
            var arena = new EnemyArena(6, isCoop: false);
            Npc boss = arena.Spawn("krampus", new Vec2(-230f, 0f));
            MotionService.Teleport(boss, new Vec2(200f, arena.Big.Pos.Y));
            MotionService.Teleport(arena.Big, new Vec2(100f, arena.Big.Pos.Y));
            StartAttack(arena, boss, "charge");
            Assert.That(arena.World.StepUntil(() => boss.BossFight.Step == BossStep.Recover, 3f), Is.True);
            float recovery = boss.Boss.Phases[0].Attacks.First(attack => attack.TypeName == "charge").Number("wallRecoverySeconds");
            Assert.That(boss.BossFight.StepLeft, Is.EqualTo(recovery).Within(0.01f));
        }

        [Test]
        public void TheChainPullsAndTheStompFollowsWithItsOwnAnnouncement()
        {
            var arena = new EnemyArena(6, isCoop: false);
            Npc boss = arena.Spawn("krampus", new Vec2(300f, 0f));
            StartAttack(arena, boss, "chain_pull");
            Assert.That(arena.World.StepUntil(() => boss.BossFight.LastAttack == "stomp", 3f), Is.True);
            Assert.That(Vec2.Distance(arena.Big.Pos, boss.Pos), Is.LessThan(120f));
            Assert.That(boss.BossFight.Step, Is.EqualTo(BossStep.Announce));
            Assert.That(boss.Brain.Plan.WindupLeft, Is.GreaterThanOrEqualTo(arena.Calm.MinBossAnnounceSeconds));
        }

        [Test]
        public void StunningInterruptsTheAttackAndTouchHurtsOnlyInItsRhythm()
        {
            var arena = new EnemyArena(6, isCoop: false);
            Npc boss = arena.Spawn("krampus", new Vec2(150f, 0f));
            StartAttack(arena, boss, "stomp");
            StatusService.Start(arena.World.Context, boss, StatusKind.Stunned, 5f, arena.Big.Id, SourceSide.Brother);
            arena.World.Step();
            Assert.That(boss.Brain.Plan, Is.Null);
            Assert.That(boss.BossFight.Step, Is.EqualTo(BossStep.Recover));
            Assert.That(boss.Status.Left(StatusKind.Stunned), Is.LessThan(5f), "Bosse sind nie lange betäubt.");

            MotionService.Teleport(arena.Big, boss.Pos + new Vec2(boss.Radius, 0f));
            int before = HitsBy(arena, boss);
            Assert.That(arena.World.StepUntil(() => boss.BossFight.Step == BossStep.Approach, 5f), Is.True);
            Assert.That(HitsBy(arena, boss), Is.EqualTo(before), "In der Erholung schadet Berührung nie.");
            arena.World.Step(10);
            Assert.That(HitsBy(arena, boss), Is.EqualTo(before + 1));
        }

        [Test]
        public void TheBossBreaksWallsOnHisWay()
        {
            var world = new TestWorld(new TestMap("####################", "#A.......#.........#", "#........#.........#",
                "#........#.........#", "#........#.........#", "####################"), floor: 6);
            Npc boss = Spawner.Spawn(world.Context, "krampus", new NpcOrigin(new Vec2(700f, 150f)));
            world.Step();
            world.Hit(boss, 1f, SourceSide.Brother, sourceId: world.Big.Id);
            Assert.That(world.StepUntil(() => boss.Pos.X < 9 * Sim.TilePx, 12f), Is.True);
        }

        [Test]
        public void SpriteAndNoticesOfTheAttacksExist()
        {
            Assert.That(TestContent.Real.Sprites.Sprites.Any(sprite => sprite.Id == BossHits.BulletSprite), Is.True);
            Assert.That(TestContent.Real.Texts.Contains(BossBrain.AnswerNotice), Is.True);
            Assert.That(TestContent.Real.Texts.Contains(ChainPullAttack.Notice), Is.True);
        }

        private static float LossOf(EnemyArena arena, Npc boss)
        {
            return arena.World.Hit(boss, 100f, SourceSide.Brother, sourceId: arena.Big.Id).HealthLost;
        }

        private static int HitsBy(EnemyArena arena, Npc boss)
        {
            return arena.World.Events.Count(happened => happened.Kind == SimEventKind.Hit && happened.SourceId == boss.Id
                && happened.TargetId == arena.Big.Id);
        }

        /// <summary>Wartet, bis der Boss diesen Angriff ansagt; vorher begonnene andere bricht ein Reset ab.</summary>
        private static void StartAttack(EnemyArena arena, Npc boss, string attack)
        {
            Vec2 brother = arena.Big.Pos;
            Vec2 home = boss.Pos;
            for (int i = 0; i < 4000; i++)
            {
                if (boss.BossFight.Step == BossStep.Announce && boss.BossFight.LastAttack == attack)
                {
                    return;
                }

                if (boss.BossFight.Step == BossStep.Announce)
                {
                    BossBrain.Interrupt(arena.World.Context, boss);
                    boss.BossFight.StepLeft = 0f;
                }

                MotionService.Teleport(boss, home);
                MotionService.Teleport(arena.Big, brother);
                arena.World.Step();
            }

            Assert.Fail("Der Boss sagt nie an: " + attack);
        }
    }
}
