using System;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft Reihenfolge, Ausschnitt, Zwischenbilder und Speicherruhe des Bildplans.</summary>
    public sealed class PlanBuilderTests
    {
        private TestWorld _world;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(
                "##############################",
                "#............................#",
                "#..A..B......................#",
                "#..n.........o...........c...#",
                "#..s.........................#",
                "#............................#",
                "##############################");
            _stage = new Stage(_world);
        }

        [Test]
        public void LayersComeInOrderAndStandingThingsByTheirFeet()
        {
            for (int i = 1; i < _stage.View.Sprites.Count; i++)
            {
                SpriteDraw before = _stage.View.Sprites[i - 1];
                SpriteDraw after = _stage.View.Sprites[i];
                Assert.That(after.Layer, Is.GreaterThanOrEqualTo(before.Layer));
                if (after.Layer == before.Layer)
                {
                    Assert.That(after.SortY, Is.GreaterThanOrEqualTo(before.SortY - 0.01f));
                }
            }
        }

        [Test]
        public void WhoStandsFurtherDownIsDrawnLater()
        {
            Npc npc = _world.Npc;
            string picture = "chars/" + npc.Character + "/";
            string hero = "chars/" + _world.Big.Class.Characters.Big + "/";
            foreach (float side in new[] { -20f, 20f })
            {
                npc.Pos = _world.Big.Pos + new Vec2(6f, side);
                npc.PrevPos = npc.Pos;
                _stage.Draw();
                bool isNpcLater = IndexOf(picture) > IndexOf(hero);
                Assert.That(isNpcLater, Is.EqualTo(side > 0f));
            }
        }

        [Test]
        public void OnlyWhatCanBeSeenIsInThePlan()
        {
            _stage.Zoom = 2.4f;
            _stage.Look = _world.Big.Pos;
            _stage.Draw();
            RectF reach = _stage.View.VisibleWorld.Inflate(200f);
            Assert.That(_stage.View.Sprites.All(draw => reach.Contains(draw.Position)), Is.True);
            Assert.That(_stage.Shown("props/crate"), Is.Empty);
            _stage.Look = _world.Spot('c');
            _stage.Draw();
            Assert.That(_stage.Shown("props/crate"), Is.Not.Empty);
        }

        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void ActorsStandBetweenTheLastTwoSteps(float alpha)
        {
            Player big = _world.Big;
            big.PrevPos = big.Pos - new Vec2(8f, 0f);
            _stage.Draw(null, alpha);
            SpriteDraw drawn = _stage.Shown("chars/" + big.Class.Characters.Big + "/").First();
            Assert.That(drawn.Position.X, Is.EqualTo(big.PrevPos.X + 8f * alpha).Within(0.01f));
        }

        [Test]
        public void TilesAreComputedAgainOnlyWhenOneChanges()
        {
            int before = _stage.Builder.TileVersion;
            for (int i = 0; i < 10; i++)
            {
                _world.Step();
                _stage.Look += new Vec2(20f, 0f);
                _stage.Draw();
            }

            Assert.That(_stage.Builder.TileVersion, Is.EqualTo(before));
            _world.Floor.Map.Replace(10, 3, _world.Floor.Map.At(0, 0));
            _stage.Draw();
            Assert.That(_stage.Builder.TileVersion, Is.EqualTo(before + 1));
        }

        [Test]
        public void AfterWarmingUpAFrameNeedsNoNewMemory()
        {
            _world.MakeFight(_world.Npc, _world.Big);
            SimEvent[] events =
            {
                new SimEvent(SimEventKind.Shot, _world.Big.Id, pos: _world.Big.Pos, dir: new Vec2(1f, 0f),
                    key: TestContent.Db.Weapons.All[0].Id),
                new SimEvent(SimEventKind.Hit, _world.Big.Id, _world.Npc.Id, _world.Npc.Pos, new Vec2(1f, 0f), 12f)
            };
            for (int i = 0; i < 200; i++)
            {
                _world.Floor.Tick++;
                _stage.Draw(events);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++)
            {
                _world.Floor.Tick++;
                _stage.Draw(events);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0L));
        }

        [Test]
        public void AMissingPictureIsLoudAndNamed()
        {
            SpriteRef missing = _stage.Sprites.FindOrMissing("props/gibt_es_nicht");
            Assert.That(missing.Exists, Is.True);
            Assert.That(_stage.Sprites.IsMissing(missing), Is.True);
            _stage.Draw();
            Assert.That(_stage.Plan.Ui.Any(item => (item.Content ?? "").Contains("props/gibt_es_nicht")), Is.True);
        }

        private int IndexOf(string keyStart)
        {
            return _stage.View.Sprites.FindIndex(draw => draw.Sprite.Key.StartsWith(keyStart, StringComparison.Ordinal));
        }
    }
}
