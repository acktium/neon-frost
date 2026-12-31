using System.Linq;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die Wege des Bots: frei bis ans Ziel, vor das erste von mehreren Schlössern, keiner durch eine Wand.</summary>
    public sealed class BotRouteTests
    {
        [Test]
        public void AFreeWayLeadsToTheGoal()
        {
            var world = new TestWorld("########", "#A....1#", "########");
            BotRoute route = Find(world);
            Assert.That(route.Exists, Is.True);
            Assert.That(route.LockedDoor, Is.Null);
            Assert.That(route.Points.Last(), Is.EqualTo(world.Spot('1')));
        }

        [Test]
        public void BehindTwoLocksTheWayEndsAtTheFirst()
        {
            var world = new TestWorld("############", "#A..L..L..1#", "############");
            BotRoute route = Find(world);
            Assert.That(route.Exists, Is.True);
            Assert.That(route.LockedDoor.TileX, Is.EqualTo(4));
            Assert.That(route.Points.Last(), Is.EqualTo(BotRoute.CenterOf(world.Context, route.LockedDoor)));
        }

        [Test]
        public void WithoutAnyWayTheRouteSaysSo()
        {
            var world = new TestWorld("########", "#A.#..1#", "########");
            Assert.That(Find(world).Exists, Is.False);
        }

        private static BotRoute Find(TestWorld world)
        {
            var route = new BotRoute();
            route.Find(world.Context, world.Big, world.Spot('1'));
            return route;
        }
    }
}
