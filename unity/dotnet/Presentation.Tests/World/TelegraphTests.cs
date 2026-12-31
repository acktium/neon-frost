using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>
    /// Prüft das Versprechen der Ansagen (W-10): Gezeichnet ist genau die Fläche, in der AttackPlan.Covers trifft. Nichts
    /// ragt heraus, und an keiner Stelle des Randes fehlt die Linie.
    /// </summary>
    public sealed class TelegraphTests
    {
        private const float TolerancePx = 3f;
        private const float GridPx = 4f;

        private TestWorld _world;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(
                "####################",
                "#..................#",
                "#..................#",
                "#..................#",
                "#.........n........#",
                "#..................#",
                "#..................#",
                "#..................#",
                "#A................B#",
                "####################");
            _stage = new Stage(_world);
        }

        [TestCase(AttackShape.Circle, 95f, 0f, 0f)]
        [TestCase(AttackShape.Sector, 80f, 0f, 0.7f)]
        [TestCase(AttackShape.Sector, 60f, 0f, 1.5f)]
        [TestCase(AttackShape.Line, 170f, 24f, 0f)]
        public void DrawnAreaIsExactlyTheAreaThatHits(AttackShape shape, float length, float halfWidth, float halfAngle)
        {
            AttackPlan plan = Announce(shape, length, halfWidth, halfAngle);
            List<SpriteDraw> strokes = Strokes();
            Assert.That(strokes, Is.Not.Empty);
            foreach (SpriteDraw stroke in strokes)
            {
                Assert.That(plan.Covers(stroke.Position, TolerancePx), Is.True, "Strich außerhalb bei " + stroke.Position);
            }

            int edges = 0;
            float reach = length + halfWidth + GridPx * 2f;
            for (float y = plan.Origin.Y - reach; y < plan.Origin.Y + reach; y += GridPx)
            {
                for (float x = plan.Origin.X - reach; x < plan.Origin.X + reach; x += GridPx)
                {
                    var point = new Vec2(x, y);
                    if (plan.Covers(point, 0f) != plan.Covers(point + new Vec2(GridPx, 0f), 0f))
                    {
                        edges++;
                        Vec2 edge = point + new Vec2(GridPx * 0.5f, 0f);
                        Assert.That(strokes.Any(stroke => IsOn(stroke, edge)), Is.True, "Randlinie fehlt bei " + edge);
                    }
                }
            }

            Assert.That(edges, Is.GreaterThan(10));
        }

        [Test]
        public void AShotLineEndsWhereTheShotEnds()
        {
            AttackPlan plan = Announce(AttackShape.Line, 200f, 2f, 0f);
            float farthest = Strokes().Max(stroke => Vec2.Dot(stroke.Position - plan.Origin, plan.Direction) + stroke.Size.X * 0.5f);
            Assert.That(farthest, Is.EqualTo(200f).Within(TolerancePx + 11f));
        }

        [Test]
        public void AFinishedPlanIsNoLongerShown()
        {
            AttackPlan plan = Announce(AttackShape.Circle, 80f, 0f, 0f);
            Assert.That(Strokes(), Is.Not.Empty);
            plan.WindupLeft = 0f;
            _stage.Draw();
            Assert.That(Strokes(), Is.Empty);
        }

        [Test]
        public void FriendlyPlansHaveAnotherColor()
        {
            Announce(AttackShape.Circle, 80f, 0f, 0f);
            Rgba hostile = Strokes().Last().Color;
            _world.Npc.AllyLeft = 5f;
            _stage.Draw();
            Rgba friendly = Strokes().Last().Color;
            Assert.That(friendly.G > friendly.R, Is.True);
            Assert.That(hostile.R > hostile.G, Is.True);
        }

        /// <summary>Kugeln treffen nicht die ganze Reichweite auf einmal; die Ansage zeigt darum Herkunft und Drehung.</summary>
        [TestCase(AttackPattern.Ring, 120f)]
        [TestCase(AttackPattern.Spiral, 275f)]
        public void ABulletPatternIsNotDrawnAsOneHugeHitArea(AttackPattern pattern, float farthestPx)
        {
            AttackPlan plan = Announce(AttackShape.Circle, 430f, 0f, 0f);
            plan.Pattern = pattern;
            plan.Arms = 3;
            _stage.Draw();
            Assert.That(Strokes(), Is.Not.Empty);
            Assert.That(Strokes().Max(stroke => Vec2.Distance(stroke.Position, plan.Origin)), Is.LessThan(farthestPx));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void ASweepShowsWhereItBegins(float turn)
        {
            AttackPlan plan = Announce(AttackShape.Sector, 200f, 0f, 0.6f);
            plan.Pattern = AttackPattern.Sweep;
            plan.TurnSign = turn;
            _stage.Draw();
            float widest = Strokes().Max(stroke => stroke.Size.Y);
            Vec2 begin = plan.Direction.Rotate(-0.6f * turn);
            Assert.That(Strokes().Where(stroke => stroke.Size.Y >= widest - 0.1f)
                .All(stroke => Vec2.Dot((stroke.Position - plan.Origin).Normalized, begin) > 0.99f), Is.True);
        }

        private AttackPlan Announce(AttackShape shape, float length, float halfWidth, float halfAngle)
        {
            Npc npc = _world.Npc;
            npc.Brain.Plan = new AttackPlan(npc.Id, _world.Big.Id, AttackRightKind.Melee, shape, 1f, 0.3f)
            {
                Origin = npc.Pos, Direction = new Vec2(0.8f, 0.6f), LengthPx = length, HalfWidthPx = halfWidth,
                HalfAngle = halfAngle, WindupLeft = 0.5f
            };
            _stage.Draw();
            return npc.Brain.Plan;
        }

        // Nur die Striche selbst, ohne ihren weichen Lichtsaum.
        private List<SpriteDraw> Strokes()
        {
            return _stage.View.Sprites.Where(draw => draw.Layer == SpriteLayer.GroundMark && draw.Sprite.Key == "fx/spark_2")
                .ToList();
        }

        private static bool IsOn(SpriteDraw stroke, Vec2 point)
        {
            Vec2 local = (point - stroke.Position).Rotate(-stroke.Rotation);
            return System.MathF.Abs(local.X) <= stroke.Size.X * 0.5f + TolerancePx
                && System.MathF.Abs(local.Y) <= stroke.Size.Y * 0.5f + TolerancePx;
        }
    }
}
