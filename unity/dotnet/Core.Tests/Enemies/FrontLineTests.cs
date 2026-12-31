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
    /// <summary>Prüft die Grenze der gleichzeitig Kämpfenden (W-10): Der Rest wartet mit Abstand, rückt nach und wehrt sich.</summary>
    public sealed class FrontLineTests
    {
        private const int Crowd = 11;

        [Test]
        public void NeverMoreThanTheLimitFightAndTheRestKeepsItsDistance()
        {
            EnemyArena arena = Full(out List<Npc> crowd);
            int limit = arena.Calm.MaxFighters;
            float walked = 0f;
            for (int i = 0; i < 20 * Sim.TickRate; i++)
            {
                arena.Fight(1f / Sim.TickRate);
                Assert.That(Fighting(crowd), Is.LessThanOrEqualTo(limit));
                walked += Waiting(crowd).Sum(npc => npc.Velocity.Length) / Sim.TickRate;
            }

            Npc[] waiting = Waiting(crowd).ToArray();
            Assert.That(waiting.Length, Is.EqualTo(Crowd - limit));
            Assert.That(waiting.All(npc => npc.Brain.Plan == null), Is.True);
            Assert.That(walked, Is.GreaterThan(500f), "Sie stehen nicht herum.");
            foreach (Npc npc in waiting)
            {
                Vec2 toTarget = (arena.Floor.FindActor(npc.Brain.TargetId).Pos - npc.Pos).Normalized;
                Assert.That(Vec2.Dot(npc.Facing, toTarget), Is.GreaterThan(0.9f), "Sie behalten ihn im Blick.");
            }
        }

        [Test]
        public void SomeoneMovesUpWhenAFighterFalls()
        {
            EnemyArena arena = Full(out List<Npc> crowd);
            Npc[] first = Waiting(crowd).ToArray();
            arena.Strike(crowd.First(npc => !npc.Brain.IsHoldingBack), 100000f);
            arena.World.Step();
            Assert.That(Fighting(crowd), Is.EqualTo(arena.Calm.MaxFighters));
            Assert.That(first.Count(npc => !npc.Brain.IsHoldingBack), Is.EqualTo(1));
        }

        [Test]
        public void WhoeverIsHitTakesDamageAndFightsBackAtOnce()
        {
            EnemyArena arena = Full(out List<Npc> crowd);
            Npc hit = Waiting(crowd).First();
            float before = hit.Health;
            arena.Strike(hit, 1f);
            Assert.That(hit.Health, Is.LessThan(before));
            Assert.That(hit.Brain.IsHoldingBack, Is.False);
            Assert.That(Fighting(crowd), Is.LessThanOrEqualTo(arena.Calm.MaxFighters));
        }

        [Test]
        public void NobodyWaitsWithABrotherRightInFrontOfHim()
        {
            EnemyArena arena = Full(out List<Npc> crowd);
            Npc near = Waiting(crowd).First();
            MotionService.Teleport(near, arena.Floor.FindActor(near.Brain.TargetId).Pos + new Vec2(30f, 0f));
            arena.World.Step();
            Assert.That(near.Brain.IsHoldingBack, Is.False);
        }

        [Test]
        public void ACyberpsychoNeverWaits()
        {
            EnemyArena arena = Full(out List<Npc> crowd);
            Npc psycho = arena.Spawn("thug", new Vec2(-200f, 60f), SpawnRole.Psycho);
            arena.World.MakeFight(psycho, arena.Big);
            arena.World.Step(2);
            Assert.That(psycho.Brain.IsHoldingBack, Is.False);
            crowd.Add(psycho);
            Assert.That(Fighting(crowd), Is.LessThanOrEqualTo(arena.Calm.MaxFighters));
        }

        private static EnemyArena Full(out List<Npc> crowd)
        {
            var arena = new EnemyArena(8);
            crowd = new List<Npc>();
            for (int i = 0; i < Crowd; i++)
            {
                Npc npc = arena.Spawn("gunner", Vec2.FromAngle(i * MathUtil.TwoPi / Crowd, 260f));
                npc.Faction = Faction.Corp;
                npc.Brain.IsProvoked = true;
                crowd.Add(npc);
            }

            foreach (Npc npc in crowd)
            {
                arena.World.MakeFight(npc, arena.Big);
            }

            arena.Fight(0.1f);
            return arena;
        }

        private static IEnumerable<Npc> Waiting(List<Npc> crowd)
        {
            return crowd.Where(npc => npc.IsStanding && npc.Brain.IsHoldingBack);
        }

        private static int Fighting(List<Npc> crowd)
        {
            return crowd.Count(npc => npc.IsStanding && npc.Brain.Mood == NpcMood.Combat && !npc.Brain.IsHoldingBack);
        }
    }
}
