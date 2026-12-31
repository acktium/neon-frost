using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft die Dächer auf echten Karten: zu, offen, durchscheinend, und dass sie nichts Wichtiges verdecken.</summary>
    public sealed class RoofTests
    {
        private static readonly string[] Levels = Enumerable.Range(1, 10).Select(floor => "e" + floor.ToString("00") + "_v01").ToArray();

        [TestCaseSource(nameof(Levels))]
        public void EveryHouseButTheArenaIsClosedAndCoversItsRooms(string level)
        {
            var city = new City(level);
            foreach (LevelRoom room in city.Floor.Level.Rooms)
            {
                int house = city.Roofs.HouseAt(room.Tiles.X, room.Tiles.Y);
                bool isCovered = house != RoofStates.None;
                Assert.That(isCovered, Is.EqualTo(room.Kind != RoomKind.Arena), room.Kind.ToString());
                Assert.That(!isCovered || city.Roofs.AlphaOf(house) == 1f, Is.True);
            }
        }

        [TestCaseSource(nameof(Levels))]
        public void NoRoofLiesOverTheStreetTheElevatorOrTheStart(string level)
        {
            var city = new City(level);
            Assert.That(city.Roofs.HouseAt(city.Floor.Elevator.Pos), Is.EqualTo(RoofStates.None));
            foreach (LevelCutCorner corner in city.Floor.Level.CutCorners)
            {
                Assert.That(city.Roofs.HouseAt(corner.TileX, corner.TileY), Is.EqualTo(RoofStates.None));
            }

            foreach (Player player in city.Floor.Players)
            {
                Assert.That(city.Roofs.HouseAt(player.Pos), Is.EqualTo(RoofStates.None));
            }
        }

        [Test]
        public void ABrotherOpensOnlyHisHouseAndItClosesAgainBehindHim()
        {
            var city = new City("e01_v01");
            Player big = city.Floor.Players[0];
            Vec2 street = big.Pos;
            Vec2 inside = city.InsideOf(0);
            big.Pos = inside;
            float fade = TestContent.Real.Tuning.Scene.Roofs.FadeSeconds;
            city.Roofs.Update(city.Floor, fade * 0.5f);
            Assert.That(city.Roofs.AlphaOf(0), Is.EqualTo(0.5f).Within(0.01f));
            city.Roofs.Update(city.Floor, fade);
            Assert.That(city.Roofs.AlphaOf(0), Is.Zero);
            Assert.That(city.Roofs.AlphaOf(1), Is.EqualTo(1f));
            big.Pos = street;
            city.Roofs.Update(city.Floor, fade * 1.1f);
            Assert.That(city.Roofs.AlphaOf(0), Is.EqualTo(1f));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void ADownedBrotherKeepsTheRoofOpen(int brother)
        {
            var city = new City("e02_v01");
            Player player = city.Floor.Players[brother];
            player.Pos = city.InsideOf(1);
            player.Mode = PlayerMode.Downed;
            city.Roofs.Update(city.Floor, 5f);
            Assert.That(city.Roofs.AlphaOf(1), Is.Zero);
        }

        [Test]
        public void AFightingEnemyShinesThroughAndAPeacefulOneDoesNot()
        {
            var city = new City("e01_v01");
            Npc npc = city.Floor.Npcs.First(other => !other.IsAlly && other.IsStanding);
            npc.Pos = city.InsideOf(1);
            npc.Brain.Mood = NpcMood.Calm;
            city.Roofs.Update(city.Floor, 5f);
            Assert.That(city.Roofs.Hides(npc.Pos), Is.True);
            npc.Brain.Mood = NpcMood.Combat;
            city.Roofs.Update(city.Floor, 5f);
            Assert.That(city.Roofs.AlphaOf(1), Is.EqualTo(TestContent.Real.Tuning.Scene.Roofs.AlarmAlpha).Within(0.001f));
        }

        [TestCaseSource(nameof(Levels))]
        public void WhoStandsBeforeTheHouseIsDrawnOverTheRoof(string level)
        {
            var city = new City(level);
            city.Look(city.Floor.Map.Bounds.Center, 0.1f);
            SpriteDraw[] roofs = city.Shown("tiles/roof/deck").ToArray();
            Assert.That(roofs, Is.Not.Empty);
            foreach (SpriteDraw roof in roofs)
            {
                // Eine Figur vor der Südwand hat ihren Fußpunkt mindestens 8 px darunter.
                float wallFoot = roof.Position.Y + TestContent.Real.Sprites.Tiles.WallHeightPx + roof.Size.Y;
                Assert.That(roof.SortY, Is.GreaterThanOrEqualTo(wallFoot));
                Assert.That(city.Shown("tiles/roof/").Max(draw => draw.SortY % 1f), Is.LessThan(0.6f));
            }
        }

        [TestCase("e01_v01", true)]
        [TestCase("e08_v01", true)]
        [TestCase("e10_v01", false)]
        public void SnowLiesOnEveryRoofUnderTheSkyAndOnNoneInTheTower(string level, bool isExpected)
        {
            var city = new City(level);
            city.Look(city.Floor.Map.Bounds.Center, 0.1f);
            SpriteDraw[] edges = city.Shown("tiles/roof/snow_edge_").ToArray();
            for (int i = 0; i < city.Floor.Level.Buildings.Count; i++)
            {
                bool hasSnow = edges.Any(edge => city.Roofs.HouseAt(edge.Position + new Vec2(0f, 40f)) == i);
                Assert.That(hasSnow, Is.EqualTo(isExpected && city.Floor.Level.Buildings[i].Kind != RoomKind.Arena), "Haus " + i);
            }
        }

        [Test]
        public void BothHalvesShowTheSameOpenHouse()
        {
            var city = new City("e01_v01");
            city.Floor.Players[0].Pos = city.InsideOf(0);
            city.Roofs.Update(city.Floor, 5f);
            city.LookSplit(city.InsideOf(0), city.InsideOf(0) + new Vec2(200f, 0f));
            Assert.That(city.DeckAlphaOver(0, city.InsideOf(0)), Is.Zero);
            Assert.That(city.DeckAlphaOver(1, city.InsideOf(0)), Is.Zero);
            Assert.That(city.DeckAlphaOver(0, city.InsideOf(1)) + city.DeckAlphaOver(1, city.InsideOf(1)), Is.GreaterThan(0));
        }

        [Test]
        public void AnOpenGoalUnderARoofIsMarkedAboveIt()
        {
            int marked = 0;
            foreach (string level in Levels)
            {
                var city = new City(level);
                foreach (Objective objective in city.Floor.Objectives)
                {
                    foreach (int id in objective.Targets)
                    {
                        if (!HudBlockers.TryLocate(city.Floor, id, out Vec2 pos) || !city.Roofs.Hides(pos))
                        {
                            continue;
                        }

                        // Eine Zielperson verrät nur ihr Haus, nicht ihren Platz darin.
                        marked++;
                        bool isFoe = city.Floor.FindNpc(id) is Npc npc && npc.Faction != Faction.Civil;
                        Vec2 center = city.Roofs.HouseCenter(pos);
                        Assert.That(city.Roofs.HouseAt(center), Is.EqualTo(city.Roofs.HouseAt(pos)), level);
                        pos = isFoe ? center : pos;
                        city.Look(pos, 1f);
                        Assert.That(city.Shown("icons/marker_objective").Any(draw => draw.Layer == SpriteLayer.Overhead
                            && Vec2.DistanceSquared(draw.Position, pos) < 40f * 40f), Is.True, level);
                    }
                }
            }

            Assert.That(marked, Is.GreaterThan(0));
        }

        [TestCase("e02_v01")]
        [TestCase("e08_v01")]
        public void AClosedRoofBetraysNoEnemy(string level)
        {
            Npc npc = EliteInside(level, false, out City city);
            string name = TestContent.Real.Affixes[npc.Affixes[0]].Name;
            Assert.That(city.Roofs.Hides(npc.Pos), Is.True);
            Assert.That(city.Plan.IsUnderRoof(npc.Pos), Is.True);
            Assert.That(city.Plan.Ui.Any(item => item.Content == name), Is.False);
            Vec2 shown = city.Plan.PlaceToShow(city.Floor, npc.Id, npc.Pos);
            Assert.That(shown, Is.EqualTo(city.Roofs.HouseCenter(npc.Pos)));
            Vec2 other = city.Plan.PlaceToShow(city.Floor, npc.Id, npc.Pos + new Vec2(-40f, 0f));
            Assert.That(other, Is.EqualTo(shown), "Wo im Haus er steht, verrät die Karte nicht.");
            var hit = new SimEvent(SimEventKind.Hit, 0, npc.Id, npc.Pos, amount: 12f);
            Assert.That(city.NumbersAfter(hit), Is.Zero);

            npc = EliteInside(level, true, out city);
            Assert.That(city.Plan.PlaceToShow(city.Floor, npc.Id, npc.Pos), Is.EqualTo(npc.Pos));
            Assert.That(city.Plan.Ui.Any(item => item.Content == name), Is.True);
            Assert.That(city.NumbersAfter(hit), Is.GreaterThan(0));
        }

        private static Npc EliteInside(string level, bool withBrother, out City city)
        {
            city = new City(level);
            Npc npc = city.Floor.Npcs.First(other => !other.IsAlly && other.IsStanding && other.Faction == Faction.Gang);
            npc.AffixList.Clear();
            npc.AffixList.Add(TestContent.Real.Affixes.All.First().Id);
            npc.Pos = npc.PrevPos = city.InsideOf(1) + new Vec2(30f, 10f);
            if (withBrother)
            {
                city.Floor.Players[0].Pos = npc.Pos + new Vec2(-30f, 0f);
            }

            city.Look(npc.Pos, 1f);
            return npc;
        }

        /// <summary>Hält eine echte Ebene und ihr Bild.</summary>
        private sealed class City
        {
            private readonly PlanBuilder _builder;
            private readonly FramePlan _plan = new FramePlan();

            public City(string level)
            {
                var app = new GameApp(TestContent.Real, new MemorySaveStore(), null,
                    new StartOptions { Seed = 3, StartFloor = int.Parse(level.Substring(1, 2)), Level = level, SkipsMenus = true });
                app.Update(new RawInput(), 1f / 60f);
                Floor = app.Session.Floor;
                _builder = new PlanBuilder(TestContent.Real, new SpriteCatalog());
                Roofs = new RoofStates(TestContent.Real.Tuning.Scene.Roofs);
                foreach (Npc npc in Floor.Npcs)
                {
                    npc.Brain.Mood = NpcMood.Calm;
                }

                Roofs.Update(Floor, 0f);
            }

            public FloorState Floor { get; }

            public RoofStates Roofs { get; }

            public FramePlan Plan => _plan;

            public int NumbersAfter(SimEvent hit)
            {
                _builder.Numbers.Clear();
                _builder.Numbers.Add(hit);
                Look(hit.Pos, 1f);
                return _plan.Ui.Count(item => item.Kind == UiKind.Text && item.Content == ((int)hit.Amount).ToString());
            }

            public Vec2 InsideOf(int house)
            {
                LevelRoom room = Floor.Level.Rooms.First(other => Roofs.HouseAt(other.Tiles.X, other.Tiles.Y) == house);
                TileRect rect = room.Tiles;
                return Floor.Map.CenterOf(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
            }

            public void Look(Vec2 pos, float zoom)
            {
                _plan.Clear();
                _plan.View(0).Center = pos;
                _plan.View(0).Zoom = zoom;
                _builder.Build(_plan, Floor, 1f);
            }

            public void LookSplit(Vec2 first, Vec2 second)
            {
                _plan.Clear();
                _plan.ViewCount = 2;
                _plan.View(0).Center = first;
                _plan.View(1).Center = second;
                _builder.Build(_plan, Floor, 1f);
            }

            public IEnumerable<SpriteDraw> Shown(string keyStart)
            {
                return _plan.View(0).Sprites.Where(draw => draw.Sprite.Key.StartsWith(keyStart, System.StringComparison.Ordinal));
            }

            public int DeckAlphaOver(int view, Vec2 pos)
            {
                Vec2 raised = pos + new Vec2(0f, TestContent.Real.Sprites.Tiles.WallTopOffsetY);
                return _plan.View(view).Sprites.Where(draw => draw.Sprite.Key == "tiles/roof/deck"
                    && new RectF(draw.Position.X, draw.Position.Y, draw.Size.X, draw.Size.Y).Contains(raised)).Sum(draw => draw.Color.A);
            }
        }
    }
}
