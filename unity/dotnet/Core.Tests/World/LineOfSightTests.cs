using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft, was die Sicht versperrt und dass sie in beide Richtungen gleich ist.</summary>
    public sealed class LineOfSightTests
    {
        [Test]
        public void WindowsAreTransparentAndWallsAndDoorsAreNot()
        {
            var world = new TestWorld("##########", "#1.W..2..#", "#3.#..4..#", "#5.D..6..#", "A");
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('1'), world.Spot('2')), Is.True);
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('3'), world.Spot('4')), Is.False);
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('5'), world.Spot('6')), Is.False);
        }

        [Test]
        public void SightPassesExactlyThroughACorner()
        {
            var world = new TestWorld("##########", "#1.......#", "#.2......#", "#..X.....#", "#...4....#", "A");
            world.Context.Map.Replace(2, 1, world.Context.Tuning.Tiles.Kinds["wall"]);
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('1'), world.Spot('2')), Is.True);
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('2'), world.Spot('4')), Is.False);
        }

        [Test]
        public void SightIsTheSameInBothDirections()
        {
            var world = new TestWorld("############", "#A.X...W...#", "#..X.c...X.#", "#....XX..c.#", "#.X.....X..#", "############");
            var rng = new Rng(5);
            for (int i = 0; i < 4000; i++)
            {
                var a = new Vec2(rng.Range(50f, 520f), rng.Range(50f, 230f));
                var b = new Vec2(rng.Range(50f, 520f), rng.Range(50f, 230f));
                Assert.That(LineOfSight.IsClear(world.Floor, a, b), Is.EqualTo(LineOfSight.IsClear(world.Floor, b, a)), a + " und " + b);
            }
        }

        [Test]
        public void AnOpenDoorLetsYouLookThrough()
        {
            var world = new TestWorld("##########", "#1..D..2.#", "##########", "A");
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('1'), world.Spot('2')), Is.False);
            TileService.Replace(world.Context, 4, 1, TileKeys.OpenDoor, 0);
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('1'), world.Spot('2')), Is.True);
        }

        [Test]
        public void OnlySightBlockingPropsBlockSightAndOnlyWhileTheyStand()
        {
            var world = new TestWorld("##########", "#1..c..2.#", "##########", "A");
            Prop prop = world.Floor.Props[0];
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('1'), world.Spot('2')), Is.EqualTo(!prop.Def.BlocksSight));
            prop.IsDestroyed = true;
            Assert.That(LineOfSight.IsClear(world.Floor, world.Spot('1'), world.Spot('2')), Is.True);
        }
    }
}
