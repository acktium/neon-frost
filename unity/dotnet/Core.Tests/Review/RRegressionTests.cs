using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Hält die Fehler fest, die die wilden Eingaben gefunden haben.</summary>
    public sealed class RRegressionTests
    {
        [Test]
        public void LootBesideAWallLiesOnTheFloor()
        {
            var world = new TestWorld("####", "#A.#", "#..#", "####");
            Pickup loot = LootService.Drop(world.Context, "medkit", new Vec2(72f, 48f * 3f + 6f));
            Assert.That(world.Context.Map.IsSolid(1, world.Context.Map.ToTile(loot.Pos.Y)), Is.False);
            Assert.That(Vec2.Distance(loot.Pos, new Vec2(72f, 48f * 3f)), Is.LessThan(24f));
        }

        [Test]
        public void WaresOfTheSpecialistsLieThereBeforeTheFirstStep()
        {
            LevelDef level = TestContent.Real.Levels.All.First(
                candidate => candidate.Stations.Any(station => station.OfferSlots.Count > 0));
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(1, "tank", "runner", startFloor: level.Floor,
                level: level.Id));
            FloorContext c = session.Context;
            Station[] dealers = c.Floor.Stations.StationList.Where(station => station.Level.OfferSlots.Count > 0).ToArray();
            Assert.That(dealers.Any(station => station.OfferList.Count > 0), Is.True);
            int[] wares = dealers.SelectMany(station => station.OfferList).ToArray();
            Assert.That(wares.All(id => c.Floor.FindPickup(id) != null), Is.True);
            session.Step(default);
            foreach (int id in wares)
            {
                Assert.That(c.Floor.FindPickup(id).PriceCredits, Is.GreaterThan(0));
            }
        }

        [Test]
        public void SomebodySavedWhileFrozenIsReallyFree()
        {
            var world = new TestWorld("####", "#AB#", "####");
            StatusService.Start(world.Context, world.Big, StatusKind.Frozen, 2f, 0, SourceSide.Npc);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Frozen));
            HealService.Revive(world.Context, world.Big, 0.4f, 0f, 0, "second");
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
            Assert.That(world.Big.Status.IsDisabled, Is.False);
        }

        [Test]
        public void SomebodyHelpedUpDoesNotSlideOnFromTheOldHit()
        {
            var world = new TestWorld("#######", "#A...B#", "#######");
            MotionService.Push(world.Context, world.Big, Vec2.Right, 600f);
            world.Hit(world.Big, 9999f);
            HealService.Revive(world.Context, world.Big, 0.5f, 0f, 0, "revive");
            Vec2 before = world.Big.Pos;
            world.Step(10);
            Assert.That(world.Big.Pos, Is.EqualTo(before));
        }
    }
}
