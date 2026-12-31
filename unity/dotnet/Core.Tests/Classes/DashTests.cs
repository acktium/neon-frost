using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>
    /// Kennwerte des Blitzschritts. Die Zahlen stehen hier mit Absicht: Der Schritt gefällt den Brüdern (W-36), eine
    /// Änderung soll auffallen.
    /// </summary>
    public sealed class DashTests
    {
        private const float DistancePx = 187f;
        private const float ProtectedSeconds = 0.35f;
        private const float CooldownSeconds = 3f;
        private const string Runner = "runner";

        [Test]
        public void CoversTheWholeDistanceInOneStep()
        {
            TestWorld world = GearWorld.Of(Runner, "############", "#A.........#", "############");
            Vec2 start = world.Big.Pos;
            world.Step(1, GearWorld.Ability(start + Vec2.Right * 300f));
            Assert.That(world.Big.Pos.X - start.X, Is.EqualTo(DistancePx).Within(0.5f));
            Assert.That(world.Big.InvulnerableLeft, Is.EqualTo(ProtectedSeconds).Within(0.02f));
            Assert.That(world.Big.Ability.CooldownLeft, Is.EqualTo(CooldownSeconds).Within(0.02f));
        }

        [Test]
        public void IsReadyAgainAfterTheCooldownAndNotBefore()
        {
            TestWorld world = GearWorld.Of(Runner, "############", "#A.........#", "############");
            PlayerCommand dash = GearWorld.Ability(world.Big.Pos + Vec2.Right * 5000f);
            world.Step(1, dash);
            world.Step((int)(CooldownSeconds * Sim.TickRate) - 20);
            world.Step(1, dash);
            Assert.That(world.CountEvents(SimEventKind.AbilityUsed), Is.EqualTo(1));
            world.Step(40);
            Assert.That(world.CountEvents(SimEventKind.AbilityReady), Is.EqualTo(1));
            world.Step(1, dash);
            Assert.That(world.CountEvents(SimEventKind.AbilityUsed), Is.EqualTo(2));
        }

        [Test]
        public void WallStopsItButSlidesNowhere()
        {
            TestWorld world = GearWorld.Of(Runner, "#####", "#A..#", "#...#", "#####");
            float y = world.Big.Pos.Y;
            float radius = MotionService.CollisionRadius(world.Context.Tuning, world.Big);
            world.Step(1, GearWorld.Ability(world.Big.Pos + Vec2.Right * 300f));
            Assert.That(world.Big.Pos.X, Is.LessThanOrEqualTo(4 * 48f - radius + 0.1f).And.GreaterThan(4 * 48f - 30f));
            Assert.That(world.Big.Pos.Y, Is.EqualTo(y).Within(0.1f));
        }

        [Test]
        public void ShocksEveryoneOnTheLineAndNobodyBesideIt()
        {
            TestWorld world = GearWorld.Of(Runner, "##########", "#A.u.....#", "#........#", "#..u.....#", "##########");
            Npc onLine = world.Floor.NpcList[0];
            Npc beside = world.Floor.NpcList[1];
            world.Step(1, GearWorld.Ability(world.Big.Pos + Vec2.Right * 300f));
            Assert.That(onLine.Health, Is.LessThan(onLine.MaxHealth));
            Assert.That(onLine.Status.Has(StatusKind.Stunned), Is.True);
            Assert.That(beside.Health, Is.EqualTo(beside.MaxHealth));
        }

        [Test]
        public void BossStopsItAndThrowsBack()
        {
            TestWorld world = GearWorld.Of(Runner, "############", "#A.........#", "#..........#", "############");
            Npc boss = GearWorld.AddNpc(world, "krampus", world.Big.Pos + Vec2.Right * 120f);
            world.Step(1, GearWorld.Ability(world.Big.Pos + Vec2.Right * 300f));
            Assert.That(world.Big.Pos.X, Is.LessThan(boss.Pos.X));
            Assert.That(world.Big.Knockback.X, Is.LessThan(0f));
        }
    }
}
