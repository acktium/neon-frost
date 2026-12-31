using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Systems
{
    /// <summary>Prüft Angriffsrechte und Ansagen: Nie zu viele, nie zu kurz, und getroffen wird nur, wo angesagt war.</summary>
    public sealed class EnemyAttackTests
    {
        [Test]
        public void EnemySeesTheBrotherApproachesAnnouncesAndHits()
        {
            var world = new TestWorld("##############", "#A......n....#", "#............#", "##############");
            world.Npc.Facing = -Vec2.Right;
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Spotted) == 1, 5f), Is.True, "entdeckt");
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.WindupStarted) == 1, 5f), Is.True, "sagt an");
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(0));
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Hit) == 1, 1f), Is.True, "trifft");
            Assert.That(world.Big.Health, Is.LessThan(world.Big.MaxHealth));
        }

        [Test]
        public void LeavingTheAnnouncedAreaAvoidsTheStrikeAndStayingDoesNot()
        {
            foreach (bool leaves in new[] { true, false })
            {
                var world = new TestWorld("##############", "#.....A.n....#", "#............#", "#............#", "##############");
                world.MakeFight(world.Npc, world.Big);
                Assert.That(world.StepUntil(() => world.Npc.Brain.Plan != null, 3f), Is.True);
                AttackPlan plan = world.Npc.Brain.Plan;
                bool wasCovered = false;
                while (world.Npc.Brain.Plan != null)
                {
                    world.Step(1, leaves ? Inputs.Walk(-Vec2.Right) : default);
                    wasCovered = plan.Covers(world.Big.Pos, world.Big.Radius);
                }

                Assert.That(wasCovered, Is.EqualTo(!leaves));
                Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(leaves ? 0 : 1));
            }
        }

        [Test]
        public void ShotFliesExactlyWhereTheLockedAnnouncementPointed()
        {
            var world = new TestWorld("################", "#.....A........#", "#..............#", "#..............#",
                "#..............#", "#.....s........#", "################");
            world.MakeFight(world.Npc, world.Big);
            Assert.That(world.StepUntil(() => world.Npc.Brain.Plan != null && world.Npc.Brain.Plan.IsLocked, 4f), Is.True);
            AttackPlan plan = world.Npc.Brain.Plan;
            Vec2 direction = plan.Direction;
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Shot) == 1, 1f, Inputs.Walk(Vec2.Right)), Is.True);
            SimEvent shot = world.Events.First(simEvent => simEvent.Kind == SimEventKind.Shot);
            Assert.That(shot.Dir, Is.EqualTo(direction));
            Assert.That(shot.Pos, Is.EqualTo(plan.Origin));
        }

        [Test]
        public void LockedAnnouncementCanNoLongerBeTurned()
        {
            var plan = new AttackPlan(1, 2, AttackRightKind.Ranged, AttackShape.Line, 1f, 0.3f) { WindupLeft = 0.5f };
            AttackDirector.Aim(plan, new Vec2(1f, 1f), Vec2.Right);
            Assert.That(plan.Direction, Is.EqualTo(Vec2.Right));
            plan.WindupLeft = 0.2f;
            AttackDirector.Aim(plan, new Vec2(9f, 9f), Vec2.Down);
            Assert.That(plan.Direction, Is.EqualTo(Vec2.Right));
            Assert.That(plan.Origin, Is.EqualTo(new Vec2(1f, 1f)));
        }

        [Test]
        public void StunCancelsTheAnnouncementAndFreesTheRight()
        {
            var world = new TestWorld("##############", "#.....A.n....#", "##############");
            world.MakeFight(world.Npc, world.Big);
            Assert.That(world.StepUntil(() => world.Npc.Brain.Plan != null, 3f), Is.True);
            StatusService.Start(world.Context, world.Npc, StatusKind.Stunned, 1f, world.Big.Id, SourceSide.Brother);
            Assert.That(world.Npc.Brain.Plan, Is.Null);
            Assert.That(world.Floor.Director.Rights, Is.Empty);
            world.Step(50);
            Assert.That(world.CountEvents(SimEventKind.Hit), Is.EqualTo(0));
        }

        [Test]
        public void DeathFreesTheRightAndRemovesTheFigure()
        {
            var world = new TestWorld("##############", "#.....A.n....#", "##############");
            Npc npc = world.Npc;
            world.MakeFight(npc, world.Big);
            Assert.That(world.StepUntil(() => npc.Brain.Plan != null, 3f), Is.True);
            world.Hit(npc, 100000f, SourceSide.Brother, sourceId: world.Big.Id);
            Assert.That(world.Floor.Director.Rights, Is.Empty);
            // Eine Tötung hält die Welt kurz an; danach verschwindet die Figur.
            Assert.That(world.StepUntil(() => world.Floor.Npcs.Count == 0, 0.3f), Is.True);
            Assert.That(world.Context.Run.Statistics.Kills, Is.EqualTo(1));
        }

        [TestCase(1)]
        [TestCase(10)]
        public void RightsNeverExceedTheLimitsAndOnlyOneStrikeIsAnnouncedPerBrother(int floor)
        {
            var world = new TestWorld(new TestMap("####################", "#s.n.s.n.s.n.s.n.s.#", "#..................#",
                "#..................#", "#n....A......B....n#", "#..................#", "#..................#",
                "#s.n.s.n.s.n.s.n.s.#", "####################"), floor: floor);
            foreach (Npc npc in world.Floor.Npcs)
            {
                world.MakeFight(npc, npc.Id % 2 == 0 ? world.Big : world.Small);
            }

            CalmTuning calm = world.Context.Tuning.Calm;
            for (int i = 0; i < 1800; i++)
            {
                foreach (Player player in world.Floor.Players)
                {
                    HealService.Heal(world.Context, player, player.MaxHealth);
                    player.InvulnerableLeft = 1f;
                }

                world.Step();
                AssertLimits(world.Floor, calm, floor);
            }

            Assert.That(world.CountEvents(SimEventKind.Shot), Is.GreaterThan(5), "Es wurde überhaupt gekämpft.");
            Assert.That(world.CountEvents(SimEventKind.Swing), Is.GreaterThan(5));
            Assert.That(world.Events.Where(simEvent => simEvent.Kind == SimEventKind.WindupStarted).Min(simEvent => simEvent.Amount),
                Is.GreaterThanOrEqualTo(calm.MinMeleeWindupSeconds));
        }

        [Test]
        public void PeacefulPeopleDoNotAttack()
        {
            var world = new TestWorld("##############", "#.....A.u....#", "##############");
            world.Step(300);
            Assert.That(world.CountEvents(SimEventKind.WindupStarted), Is.EqualTo(0));
        }

        private static void AssertLimits(FloorState floor, CalmTuning calm, int number)
        {
            Assert.That(AttackDirector.Count(floor, AttackRightKind.Ranged),
                Is.LessThanOrEqualTo(calm.ShootersTotalByFloor[number - 1]));
            foreach (Player player in floor.Players)
            {
                Assert.That(AttackDirector.Count(floor, AttackRightKind.Ranged, player.Id),
                    Is.LessThanOrEqualTo(calm.ShootersPerBrotherByFloor[number - 1]));
                Assert.That(AttackDirector.Count(floor, AttackRightKind.Melee, player.Id),
                    Is.LessThanOrEqualTo(calm.BrawlersPerBrotherByFloor[number - 1]));
                IEnumerable<Npc> striking = floor.Npcs.Where(npc => npc.Brain.Plan != null
                    && npc.Brain.Plan.Kind == AttackRightKind.Melee && npc.Brain.Plan.TargetId == player.Id);
                Assert.That(striking.Count(), Is.LessThanOrEqualTo(1));
            }

            foreach (Npc npc in floor.Npcs)
            {
                Assert.That(npc.Brain.Plan == null || AttackDirector.HasRight(floor, npc.Id), Is.True, "Ansage ohne Recht");
            }
        }
    }
}
