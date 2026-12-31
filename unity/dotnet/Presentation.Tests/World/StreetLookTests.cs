using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft die Zeichnung der Stadt auf echten Karten: Bahnen, Weg, Schneekanten, Vorplatz, Tanzfläche, Schilder.</summary>
    public sealed class StreetLookTests
    {
        private static readonly string[] Levels = Enumerable.Range(1, 10).Select(floor => "e" + floor.ToString("00") + "_v01").ToArray();

        [TestCaseSource(nameof(Levels))]
        public void LanesFollowTheHousesAndNeverEnterThem(string level)
        {
            FloorState floor = new LevelView(level).Floor;
            var plan = new StreetPlan();
            plan.Read(floor);
            int lanes = 0;
            for (int y = 0; y < floor.Map.Height; y++)
            {
                for (int x = 0; x < floor.Map.Width; x++)
                {
                    if (plan.LaneAt(x, y) == StreetPlan.None)
                    {
                        continue;
                    }

                    lanes++;
                    Assert.That(floor.Map.IsSolid(x, y), Is.False);
                    Assert.That(floor.RoomAt(floor.Map.CenterOf(x, y)), Is.Null);
                }
            }

            Assert.That(lanes, Is.GreaterThan(40));
        }

        [TestCaseSource(nameof(Levels))]
        public void ConnectionsOfLanesAndWayAreMutual(string level)
        {
            FloorState floor = new LevelView(level).Floor;
            var plan = new StreetPlan();
            plan.Read(floor);
            int way = 0;
            for (int y = 0; y < floor.Map.Height; y++)
            {
                for (int x = 0; x < floor.Map.Width; x++)
                {
                    way += plan.IsWay(x, y) ? 1 : 0;
                    for (int side = 0; side < EdgeSet.Sides; side++)
                    {
                        if ((plan.LaneMask(x, y) & 1 << side) != 0)
                        {
                            int back = plan.LaneMask(x + EdgeSet.StepX(side), y + EdgeSet.StepY(side));
                            Assert.That(back & 1 << (side + 2) % EdgeSet.Sides, Is.Not.Zero);
                        }
                    }
                }
            }

            Assert.That(way, Is.GreaterThan(10));
        }

        [Test]
        public void SnowDriftsIntoItsNeighborsInsteadOfEndingInAStraightEdge()
        {
            var stage = new LevelView("e01_v01");
            stage.SeeAll();
            Assert.That(stage.Shown("tiles/common/snow_spill_"), Is.Not.Empty);
            Assert.That(stage.Shown("tiles/overlay/snow_edge_"), Is.Empty);
        }

        [Test]
        public void TheForecourtOfTheTowerLiesInTheCityAndTheLobbyDoesNot()
        {
            var stage = new LevelView("e09_v01");
            stage.SeeAll();
            LevelDef level = stage.Floor.Level;
            float edge = (level.RoofedTiles[0].Y + level.RoofedTiles[0].Height) * level.TileSizePx;
            List<SpriteDraw> streets = stage.Shown("tiles/").Where(draw => draw.Sprite.Key.Contains("/street_")
                && !draw.Sprite.Key.Contains("overlay")).ToList();
            Assert.That(streets.Any(draw => draw.Position.Y >= edge), Is.True);
            Assert.That(streets.Any(draw => draw.Position.Y < edge), Is.True);
            Assert.That(streets.All(draw => draw.Sprite.Key.StartsWith(
                draw.Position.Y >= edge ? "tiles/corporate/" : "tiles/north_tower/")));
        }

        [Test]
        public void ADanceFloorShowsFieldsAndRingsAndChangesWithTheBeat()
        {
            var stage = new LevelView("e01_v01");
            LevelZone zone = stage.Floor.Level.Zones.First(z => z.Kind == ZoneKind.DanceFloor);
            stage.LookAt(zone.Position, 1f);
            SpriteDraw[] before = stage.Shown("fx/dance_field").ToArray();
            Assert.That(before.Length, Is.GreaterThan(3));
            var floorRect = new RectF(zone.Position.X, zone.Position.Y, zone.WidthPx, zone.HeightPx);
            Assert.That(before.Count(draw => floorRect.Contains(draw.Position)), Is.GreaterThan(3));
            stage.Floor.Tick += Sim.TickRate * 2;
            stage.LookAt(zone.Position, 1f);
            SpriteDraw[] after = stage.Shown("fx/dance_field").ToArray();
            Assert.That(after[0].Color.R != before[0].Color.R || after[0].Color.G != before[0].Color.G, Is.True);
        }

        [TestCaseSource(nameof(Levels))]
        public void SignsAreFewAndKeepTheirDistance(string level)
        {
            var stage = new LevelView(level);
            stage.SeeAll();
            SpriteDraw[] signs = stage.Shown("fx/wall_sign_").ToArray();
            Assert.That(signs.Length, Is.LessThanOrEqualTo(TestContent.Real.Tuning.Scene.Signs.MaxCount));
            Assert.That(signs.Select(sign => sign.Sprite.Key).Distinct().Count(), Is.EqualTo(signs.Length));
            foreach (SpriteDraw sign in signs)
            {
                Assert.That(signs.Count(other => Vec2.DistanceSquared(other.Position, sign.Position) < 200f * 200f), Is.EqualTo(1));
            }
        }

        [Test]
        public void OnlyTheHurtShowABar()
        {
            var world = new TestWorld("############", "#..A..B.n..#", "#..........#", "############");
            var stage = new Stage(world);
            int before = stage.View.Sprites.Count(IsHostileBar);
            world.Npc.Health = world.Npc.MaxHealth * 0.5f;
            stage.Draw();
            Assert.That(before, Is.Zero);
            Assert.That(stage.View.Sprites.Single(IsHostileBar).Size.X, Is.EqualTo(15f).Within(0.01f));
        }

        [Test]
        public void EachBrotherCarriesHisNumberWhileHeStands()
        {
            var world = new TestWorld("############", "#..A..B....#", "#..........#", "############");
            var stage = new Stage(world);
            Assert.That(stage.Shown("icons/marker_p1").Count(), Is.EqualTo(1));
            Assert.That(stage.Shown("icons/marker_p2").Count(), Is.EqualTo(1));
            Assert.That(stage.Shown("icons/marker_p1").Single().Layer, Is.EqualTo(SpriteLayer.Overhead));
        }

        [Test]
        public void ADoubleStepLeavesTwoFootprintsOutsideAndNoneInside()
        {
            foreach (bool isOutdoor in new[] { true, false })
            {
                var map = new TestMap("############", "#..A..B....#", "#..........#", "############") { IsOutdoor = isOutdoor };
                var world = new TestWorld(map);
                var stage = new Stage(world);
                world.Big.Velocity = new Vec2(100f, 0f);
                stage.Draw(new SimEvent(SimEventKind.Footstep, world.Big.Id, pos: world.Big.Pos, key: "snow"));
                Assert.That(stage.Shown("fx/decal_snow_footprint").Count(), Is.EqualTo(isOutdoor ? 2 : 0));
            }
        }

        private static bool IsHostileBar(SpriteDraw draw)
        {
            return draw.Layer == SpriteLayer.Overhead && draw.Color == new Rgba(255, 70, 70) && draw.Size.Y == 4f;
        }

        /// <summary>Zeigt eine echte Karte aus frei gewählter Höhe.</summary>
        private sealed class LevelView
        {
            private readonly PlanBuilder _builder;
            private readonly FramePlan _plan = new FramePlan();

            public LevelView(string level)
            {
                var app = new GameApp(TestContent.Real, new MemorySaveStore(), null,
                    new StartOptions { Seed = 3, StartFloor = int.Parse(level.Substring(1, 2)), Level = level, SkipsMenus = true });
                app.Update(new RawInput(), 1f / 60f);
                Floor = app.Session.Floor;
                _builder = new PlanBuilder(TestContent.Real, new SpriteCatalog());
            }

            public FloorState Floor { get; }

            public void SeeAll()
            {
                LookAt(Floor.Map.Bounds.Center, 0.1f);
            }

            public void LookAt(Vec2 pos, float zoom)
            {
                _plan.Clear();
                _plan.View(0).Center = pos;
                _plan.View(0).Zoom = zoom;
                _builder.Build(_plan, Floor, 1f);
            }

            public IEnumerable<SpriteDraw> Shown(string keyStart)
            {
                return _plan.View(0).Sprites.Where(draw => draw.Sprite.Key.StartsWith(keyStart, System.StringComparison.Ordinal));
            }
        }
    }
}
