using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft Wege: begehbar mit dem ganzen Körper, begrenzt, und unabhängig davon, wer vorher gefragt hat.</summary>
    public sealed class PathFinderTests
    {
        private const float Radius = PathFinder.DefaultRadius;

        private static PathQuery Query(Vec2 from, Vec2 to)
        {
            return new PathQuery { From = from, To = to, Radius = Radius };
        }

        private static PathQuery KeyholderQuery(Vec2 from, Vec2 to)
        {
            return new PathQuery { From = from, To = to, Radius = Radius, CanOpenLocked = true, NodeBudget = 100000 };
        }

        private static void AssertWalkable(FloorState floor, Vec2 from, IEnumerable<Vec2> path)
        {
            foreach (Vec2 point in path)
            {
                Assert.That(SweepTest.IsClear(floor, from, point, Radius, false, true), Is.True, from + " nach " + point);
                from = point;
            }
        }

        [Test]
        public void PathLeadsAroundTheWallAndGivesUpWithinItsBudget()
        {
            var world = new TestWorld("##########", "#1.X..2..#", "#..X.....#", "#..X.....#", "#........#", "A");
            var path = new List<Vec2>();
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('1'), world.Spot('2'), path, nodeBudget: 3), Is.False);
            Assert.That(path, Is.Empty);
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('1'), world.Spot('2'), path), Is.True);
            Assert.That(path[path.Count - 1], Is.EqualTo(world.Spot('2')));
            AssertWalkable(world.Floor, world.Spot('1'), path);
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('1'), world.Spot('2'), path, nodeBudget: 3), Is.False,
                "Der gewachsene Baum darf eine knappe Suche nicht reicher machen.");
        }

        [Test]
        public void WhoMayNotOpenALockDoesNotCutItsCorner()
        {
            // Neben der verriegelten Tür steht die Wand offen, wie nach einer Sprengung.
            var world = new TestWorld("##########", "#...X....#", "#.1.L..2.#", "#........#", "#...X....#", "A");
            var path = new List<Vec2>();
            for (int i = 0; i < 40; i++)
            {
                Vec2 from = world.Spot('1') + new Vec2(i % 8 * 6f, i / 8 * 8f);
                Assert.That(PathFinder.TryFind(world.Floor, Query(from, world.Spot('2')), path), Is.True);
                Vec2 at = from;
                foreach (Vec2 point in path)
                {
                    bool isClear = SweepTest.IsClear(world.Floor, at, point, Radius, false, canOpenLocked: false);
                    Assert.That(isClear, Is.True, at + " nach " + point);
                    at = point;
                }
            }
        }

        [Test]
        public void ThereIsNoPathThroughSolidWalls()
        {
            var world = new TestWorld("##########", "#1.X..2..#", "####.....#", "A");
            var path = new List<Vec2> { Vec2.Zero };
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('1'), world.Spot('2'), path), Is.False);
            Assert.That(path, Is.Empty);
        }

        [Test]
        public void ClosedDoorsAreWalkableAndLockedOnesOnlyWithAKey()
        {
            var closed = new TestWorld("##########", "#1..D..2.#", "##########", "A");
            var path = new List<Vec2>();
            Assert.That(PathFinder.TryFind(closed.Floor, closed.Spot('1'), closed.Spot('2'), path), Is.True);

            var locked = new TestWorld("##########", "#1..L..2.#", "##########", "A");
            PathQuery query = Query(locked.Spot('1'), locked.Spot('2'));
            Assert.That(PathFinder.TryFind(locked.Floor, query, path), Is.False);
            query.CanOpenLocked = true;
            Assert.That(PathFinder.TryFind(locked.Floor, query, path), Is.True);
            query.CanOpenLocked = false;
            TileService.Replace(locked.Context, 4, 1, TileKeys.Door, 0);
            Assert.That(PathFinder.TryFind(locked.Floor, query, path), Is.True);
        }

        [Test]
        public void ADestroyedWallOpensAWay()
        {
            var world = new TestWorld("##########", "#1.#..2..#", "####.....#", "A");
            var path = new List<Vec2>();
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('1'), world.Spot('2'), path), Is.False);
            Assert.That(TileService.Damage(world.Context, 3, 1, 1e6f, 0), Is.True);
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('1'), world.Spot('2'), path), Is.True);
        }

        [Test]
        public void ADestroyedPropOpensAWay()
        {
            var world = new TestWorld("##########", "#1.Xc####.", "#..X2.####", "####.#####", "A");
            var path = new List<Vec2>();
            Prop crate = world.Floor.Props[0];
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('2'), crate.Body.Center, path), Is.True);
            Assert.That(path[path.Count - 1], Is.Not.EqualTo(crate.Body.Center), "Im Kasten kann niemand stehen.");
            PropDamageService.Damage(world.Context, crate, 1e6f, 0, SourceSide.World);
            Assert.That(PathFinder.TryFind(world.Floor, world.Spot('2'), crate.Body.Center, path), Is.True);
            Assert.That(path[path.Count - 1], Is.EqualTo(crate.Body.Center));
        }

        [Test]
        public void AnUnreachableGoalIsApproachedOnlyOnRequest()
        {
            var world = new TestWorld("############", "#1......X2.#", "#.......X..#", "############", "A");
            var path = new List<Vec2>();
            PathQuery query = Query(world.Spot('1'), world.Spot('2'));
            Assert.That(PathFinder.TryFind(world.Floor, query, path), Is.False);
            query.AllowPartial = true;
            Assert.That(PathFinder.TryFind(world.Floor, query, path), Is.True);
            Assert.That(world.Floor.Map.ToTile(path[path.Count - 1].X), Is.EqualTo(7));
            AssertWalkable(world.Floor, world.Spot('1'), path);
        }

        [Test]
        public void ABigBodyTakesTheWideWay()
        {
            var world = new TestWorld("############", "#1...X...2.#", "#..........#", "#....X.....#", "#..........#", "#..........#",
                "############", "A");
            var path = new List<Vec2>();
            PathQuery query = Query(world.Spot('1'), world.Spot('2'));
            query.Radius = 30f;
            Assert.That(PathFinder.TryFind(world.Floor, query, path), Is.True);
            Assert.That(path.Max(point => point.Y), Is.GreaterThan(4 * 48f), "Durch die Lücke von einer Kachel passt er nicht.");
        }

        [Test]
        public void PathsOnRealFloorsDoNotDependOnWhoAskedBefore()
        {
            foreach (int number in new[] { 1, 5, 9 })
            {
                FloorState warm = RealFloor(number);
                FloorState cold = RealFloor(number);
                Vec2 goal = warm.Players[0].Pos;
                var ignored = new List<Vec2>();
                foreach (Npc npc in warm.Npcs)
                {
                    PathFinder.TryFind(warm, KeyholderQuery(npc.Pos, goal), ignored);
                }

                Npc last = warm.Npcs[warm.Npcs.Count - 1];
                var warmPath = new List<Vec2>();
                var coldPath = new List<Vec2>();
                Assert.That(PathFinder.TryFind(warm, KeyholderQuery(last.Pos, goal), warmPath), Is.True);
                Assert.That(PathFinder.TryFind(cold, KeyholderQuery(last.Pos, goal), coldPath), Is.True);
                Assert.That(warmPath, Is.EqualTo(coldPath));
                AssertWalkable(warm, last.Pos, warmPath);
            }
        }

        [Test]
        public void AChangedWorldGivesTheSamePathsAsAFreshOne()
        {
            var rows = new[] { "############", "#1..#...o.2#", "#..c#..c...#", "#...Xc.....#", "#...#..#...#", "############", "A" };
            var warm = new TestWorld(rows);
            var path = new List<Vec2>();
            PathFinder.TryFind(warm.Floor, warm.Spot('1'), warm.Spot('2'), path);
            var cold = new TestWorld(rows);
            foreach (TestWorld world in new[] { warm, cold })
            {
                TileService.Damage(world.Context, 4, 2, 1e6f, 0);
                world.Floor.Props[1].IsDestroyed = true;
            }

            var fresh = new List<Vec2>();
            Assert.That(PathFinder.TryFind(warm.Floor, warm.Spot('1'), warm.Spot('2'), path), Is.True);
            Assert.That(PathFinder.TryFind(cold.Floor, cold.Spot('1'), cold.Spot('2'), fresh), Is.True);
            Assert.That(path, Is.EqualTo(fresh));
        }

        [Test]
        public void PreparedNetsGiveTheSamePaths()
        {
            FloorState prepared = RealFloor(out TuningSet tuning);
            FloorState fresh = RealFloor(out _);
            PathFinder.Prepare(prepared, tuning);
            var first = new List<Vec2>();
            var second = new List<Vec2>();
            int found = 0;
            foreach (Npc npc in prepared.Npcs)
            {
                var query = new PathQuery
                {
                    From = npc.Pos, To = prepared.Players[0].Pos, Radius = MotionService.CollisionRadius(tuning, npc),
                        IsFlying = npc.IsFlying,
                    CanOpenLocked = DoorRights.CanUnlock(tuning.Doors, npc.Faction)
                };
                bool isFound = PathFinder.TryFind(prepared, query, first);
                Assert.That(PathFinder.TryFind(fresh, query, second), Is.EqualTo(isFound));
                Assert.That(first, Is.EqualTo(second));
                found += isFound ? 1 : 0;
            }

            Assert.That(found, Is.GreaterThan(3));
        }

        private static FloorState RealFloor(out TuningSet tuning)
        {
            tuning = TestContent.Real.Tuning;
            return GameSession.StartRun(TestContent.Real, new RunSetup(11UL, "runner", "ghost")).Floor;
        }

        [Test]
        public void HuntersOfTheSameBrotherShareOneSearch()
        {
            FloorState floor = RealFloor(3);
            var path = new List<Vec2>();
            foreach (Npc npc in floor.Npcs.Where(npc => !npc.IsFlying))
            {
                PathFinder.TryFind(floor, npc.Pos, floor.Players[0].Pos, path);
            }

            Assert.That(floor.PropGrid.NavFor(floor).TreeCount, Is.EqualTo(1));
        }

        [Test]
        public void AFollowedPathArrives()
        {
            var world = new TestWorld("############", "#A...X...2.#", "#.c..X.c...#", "#....D.....#", "#..X.X...c.#", "############");
            var path = new List<Vec2>();
            Player brother = world.Big;
            Assert.That(PathFinder.TryFind(world.Floor, brother.Pos, world.Spot('2'), path), Is.True);
            TileService.Replace(world.Context, 5, 3, TileKeys.OpenDoor, 0);
            foreach (Vec2 point in path)
            {
                for (int i = 0; i < 400 && Vec2.Distance(brother.Pos, point) > 2f; i++)
                {
                    MotionService.Move(world.Context, brother, (point - brother.Pos).ClampLength(3f));
                }
            }

            Assert.That(Vec2.Distance(brother.Pos, world.Spot('2')), Is.LessThan(3f));
        }

        private static FloorState RealFloor(int number)
        {
            return GameSession.StartRun(TestContent.Real, new RunSetup(4, "runner", "ghost", startFloor: number)).Floor;
        }
    }
}
