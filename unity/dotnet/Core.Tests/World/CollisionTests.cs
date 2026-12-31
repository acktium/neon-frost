using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft Bewegung an Wänden, Kanten und Ecken, den Kontakt von Kugeln und die Suche nach freien Plätzen.</summary>
    public sealed class CollisionTests
    {
        private const float SnugPx = 0.2f;

        private static float RadiusOf(TestWorld world, Actor actor)
        {
            return MotionService.CollisionRadius(world.Context.Tuning, actor);
        }

        [Test]
        public void SomeonePlacedTooCloseToACornerStepsAsideOnArrival()
        {
            var world = new TestWorld("##########", "#A.......#", "##########");
            var corner = new Vec2(8.9f * 48f, 1.9f * 48f);
            string kind = world.Context.Content.Enemies.All[0].Id;
            Npc npc = Spawner.Create(world.Context, kind, new NpcOrigin(corner, SpawnRole.None), null, null);
            Assert.That(Collision.IsFree(world.Floor, npc.Pos, RadiusOf(world, npc)), Is.True);
            Assert.That(Vec2.Distance(npc.Pos, corner), Is.LessThan(48f));
        }

        [Test]
        public void ABodyEndsFlushAtTheWall()
        {
            var world = new TestWorld("##########", "#A.......#", "##########");
            MotionService.Move(world.Context, world.Big, new Vec2(2000f, 0f));
            float wall = 9 * 48f - RadiusOf(world, world.Big);
            Assert.That(world.Big.Pos.X, Is.EqualTo(wall).Within(SnugPx));
            Assert.That(Collision.IsFree(world.Floor, world.Big.Pos, RadiusOf(world, world.Big)), Is.True);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void ABodySlidesAlongTheWall(float sign)
        {
            var world = new TestWorld("##########", "#........#", "#...A....#", "#........#", "##########");
            float start = world.Big.Pos.X;
            MotionService.Move(world.Context, world.Big, new Vec2(90f * sign, 300f));
            Assert.That(world.Big.Pos.X - start, Is.EqualTo(90f * sign).Within(SnugPx));
            Assert.That(world.Big.Pos.Y, Is.EqualTo(4 * 48f - RadiusOf(world, world.Big)).Within(SnugPx));
        }

        [Test]
        public void NothingTunnelsThroughAWallHoweverFast()
        {
            var world = new TestWorld("##########", "#A..X....#", "##########");
            foreach (float speed in new[] { 40f, 200f, 1000f, 9000f })
            {
                MotionService.Teleport(world.Big, world.Spot('A'));
                MotionService.Move(world.Context, world.Big, new Vec2(speed, 0f));
                Assert.That(world.Big.Pos.X, Is.LessThan(4 * 48f), "Strecke " + speed);
            }
        }

        [Test]
        public void PushingAgainstAWallForMinutesNeverCreepsInside()
        {
            var world = new TestWorld("##########", "#A.......#", "##########");
            float radius = RadiusOf(world, world.Big);
            for (int i = 0; i < 20000; i++)
            {
                MotionService.Move(world.Context, world.Big, new Vec2(3f, 2f));
            }

            Assert.That(Collision.Depth(world.Floor, world.Big.Pos, radius, false), Is.LessThanOrEqualTo(Collision.TolerancePx));
        }

        [Test]
        public void ABodyRoundsACornerItOnlyGrazes()
        {
            var world = new TestWorld("##########", "#A.......#", "#...X....#", "#........#", "##########");
            float grazing = 2 * 48f - RadiusOf(world, world.Big) + 3f;
            MotionService.Teleport(world.Big, new Vec2(3 * 48f, grazing));
            for (int i = 0; i < 120; i++)
            {
                MotionService.Move(world.Context, world.Big, new Vec2(2.5f, 0f));
            }

            Assert.That(world.Big.Pos.X, Is.GreaterThan(6 * 48f));
        }

        [Test]
        public void AFlatWallNeverPushesSideways()
        {
            var world = new TestWorld("##########", "#A..X....#", "#...X....#", "#...X....#", "##########");
            MotionService.Teleport(world.Big, new Vec2(3 * 48f, 2.5f * 48f));
            MotionService.Move(world.Context, world.Big, new Vec2(200f, 0f));
            Assert.That(world.Big.Pos.Y, Is.EqualTo(2.5f * 48f).Within(0.001f));
        }

        [Test]
        public void WhoIsStuckMayWalkOutButNotDeeper()
        {
            var world = new TestWorld("##########", "#A..X....#", "##########");
            var stuck = new Vec2(4 * 48f + 4f, 1.5f * 48f);
            MotionService.Teleport(world.Big, stuck);
            MotionService.Move(world.Context, world.Big, new Vec2(10f, 0f));
            Assert.That(world.Big.Pos.X, Is.EqualTo(stuck.X).Within(SnugPx));
            MotionService.Move(world.Context, world.Big, new Vec2(-40f, 0f));
            Assert.That(world.Big.Pos.X, Is.EqualTo(stuck.X - 40f).Within(SnugPx));
        }

        [Test]
        public void PropsStopWalkersButNotFlyers()
        {
            var world = new TestWorld("##########", "#A..c....#", "##########");
            MotionService.Move(world.Context, world.Big, new Vec2(300f, 0f));
            Assert.That(world.Big.Pos.X, Is.LessThan(world.Floor.Props[0].Body.Left));
            MotionService.Teleport(world.Big, world.Spot('A'));
            world.Big.IsFlying = true;
            MotionService.Move(world.Context, world.Big, new Vec2(300f, 0f));
            Assert.That(world.Big.Pos.X, Is.GreaterThan(world.Floor.Props[0].Body.Right));
        }

        [Test]
        public void AWallTakesKnockbackOnlyInItsOwnDirection()
        {
            var world = new TestWorld("##########", "#A.......#", "#........#", "#........#", "##########");
            MotionService.Teleport(world.Big, new Vec2(48f + RadiusOf(world, world.Big), 100f));
            world.Big.Knockback = new Vec2(-400f, 200f);
            MotionService.StepKnockback(world.Context, world.Big);
            Assert.That(world.Big.Knockback.X, Is.EqualTo(0f));
            Assert.That(world.Big.Knockback.Y, Is.GreaterThan(0f));
            Assert.That(world.Big.Health, Is.EqualTo(world.Big.MaxHealth));
        }

        [Test]
        public void TeleportLeavesNoTrail()
        {
            var world = new TestWorld("##########", "#A......1#", "##########");
            MotionService.Teleport(world.Big, world.Spot('1'));
            Assert.That(world.Big.PrevPos, Is.EqualTo(world.Spot('1')));
        }

        [Test]
        public void ABulletStopsAtTheFirstThingOnItsWay()
        {
            var world = new TestWorld("##########", "#A..c.X..#", "##########");
            Vec2 from = world.Spot('A');
            Assert.That(Collision.FindBulletHit(world.Floor, from, from + new Vec2(5000f, 0f), out WorldHit hit), Is.True);
            Assert.That(hit.Prop, Is.SameAs(world.Floor.Props[0]));
            Assert.That(hit.Pos.X, Is.EqualTo(hit.Prop.Body.Left).Within(SnugPx));
            Assert.That(hit.Normal, Is.EqualTo(new Vec2(-1f, 0f)));

            hit.Prop.IsDestroyed = true;
            Assert.That(Collision.FindBulletHit(world.Floor, from, from + new Vec2(5000f, 0f), out hit), Is.True);
            Assert.That(hit.TileX, Is.EqualTo(6));
        }

        [Test]
        public void FreeSpotStaysOnTheSameSideOfTheWall()
        {
            var world = new TestWorld("##########", "#A.cX....#", "#...X....#", "##########");
            Vec2 wish = world.Floor.Props[0].Body.Center;
            Assert.That(FreeSpot.TryFind(world.Floor, wish, 12f, out Vec2 spot), Is.True);
            Assert.That(Collision.IsFree(world.Floor, spot, 12f), Is.True);
            Assert.That(spot.X, Is.LessThan(4 * 48f));
        }

        [Test]
        public void FreeSpotLeavesAWallAndAdmitsWhenThereIsNone()
        {
            var world = new TestWorld("##########", "#A.......#", "##########");
            var inWall = new Vec2(5.5f * 48f, 2.5f * 48f);
            Assert.That(FreeSpot.TryFind(world.Floor, inWall, 12f, out Vec2 spot), Is.True);
            Assert.That(Collision.IsFree(world.Floor, spot, 12f), Is.True);
            Assert.That(FreeSpot.TryFind(world.Floor, inWall, 40f, out _), Is.False);
        }
    }
}
