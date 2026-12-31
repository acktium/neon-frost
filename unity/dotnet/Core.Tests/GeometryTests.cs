using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NUnit.Framework;

namespace NeonFrost.Core.Tests
{
    /// <summary>Prüft Vektoren, Rechtecke und Schnittfragen.</summary>
    public sealed class GeometryTests
    {
        private const float Tiny = 0.0005f;
        private static readonly RectF Box = new RectF(10f, 10f, 20f, 20f);

        [Test]
        public void VectorBasics()
        {
            var v = new Vec2(3f, 4f);
            Assert.AreEqual(5f, v.Length);
            Assert.That(v.Normalized.Length, Is.EqualTo(1f).Within(Tiny));
            Assert.AreEqual(Vec2.Zero, Vec2.Zero.Normalized);
            Assert.AreEqual(new Vec2(5f, 8f), v * 2f - new Vec2(1f, 0f));
            Assert.AreEqual(11f, Vec2.Dot(v, new Vec2(1f, 2f)));
            Assert.AreEqual(2f, Vec2.Cross(v, new Vec2(1f, 2f)));
            Assert.AreEqual(new Vec2(2f, 3f), Vec2.Lerp(new Vec2(1f, 1f), new Vec2(3f, 5f), 0.5f));
        }

        [Test]
        public void RotateByQuarterTurnPointsDown()
        {
            Vec2 turned = Vec2.Right.Rotate(MathF.PI / 2f);
            Assert.That(turned.X, Is.EqualTo(0f).Within(Tiny));
            Assert.That(turned.Y, Is.EqualTo(1f).Within(Tiny));
            Assert.That(turned.Angle, Is.EqualTo(MathF.PI / 2f).Within(Tiny));
        }

        [TestCase(5f, 20f, 4f, false)]
        [TestCase(5f, 20f, 5f, false, Description = "nur Berührung")]
        [TestCase(5f, 20f, 6f, true)]
        [TestCase(20f, 20f, 1f, true, Description = "ganz im Rechteck")]
        [TestCase(7f, 7f, 4f, false, Description = "an der Ecke vorbei")]
        [TestCase(7f, 7f, 4.5f, true)]
        public void CircleAgainstRect(float x, float y, float radius, bool expected)
        {
            Assert.AreEqual(expected, Geometry.CircleOverlapsRect(new Vec2(x, y), radius, Box));
        }

        [TestCase(5f, 20f)]
        [TestCase(12f, 20f)]
        [TestCase(20f, 28f)]
        [TestCase(9f, 9f)]
        public void PushMovesTheCircleJustOutside(float x, float y)
        {
            var center = new Vec2(x, y);
            Assert.That(Geometry.CircleOverlapsRect(center, 6f, Box, out Vec2 push), Is.True);
            Vec2 outside = center + push;
            Assert.That(Geometry.CircleOverlapsRect(outside, 6f - 0.01f, Box), Is.False);
            Assert.That(Geometry.CircleOverlapsRect(outside, 6f + 0.01f, Box), Is.True);
        }

        [Test]
        public void SegmentAgainstRectFindsEarliestContact()
        {
            Assert.That(Geometry.SegmentHitsRect(new Vec2(0f, 20f), new Vec2(40f, 20f), Box, out float t), Is.True);
            Assert.That(t, Is.EqualTo(0.25f).Within(Tiny));
            Assert.That(Geometry.SegmentHitsRect(new Vec2(40f, 20f), new Vec2(0f, 20f), Box, out t), Is.True);
            Assert.That(t, Is.EqualTo(0.25f).Within(Tiny));
            Assert.That(Geometry.SegmentHitsRect(new Vec2(20f, 20f), new Vec2(99f, 20f), Box, out t), Is.True);
            Assert.AreEqual(0f, t);
        }

        [TestCase(0f, 20f, 9f, 20f, Description = "endet davor")]
        [TestCase(0f, 5f, 40f, 5f, Description = "läuft parallel vorbei")]
        [TestCase(0f, 15f, 15f, 0f, Description = "schneidet die Ecke nicht")]
        [TestCase(40f, 20f, 50f, 20f, Description = "läuft weg")]
        public void SegmentMissesRect(float x1, float y1, float x2, float y2)
        {
            Assert.That(Geometry.SegmentHitsRect(new Vec2(x1, y1), new Vec2(x2, y2), Box, out _), Is.False);
        }

        [Test]
        public void SegmentAgainstCircle()
        {
            var center = new Vec2(50f, 0f);
            Assert.That(Geometry.SegmentHitsCircle(Vec2.Zero, new Vec2(100f, 0f), center, 10f, out float t), Is.True);
            Assert.That(t, Is.EqualTo(0.4f).Within(Tiny));
            Assert.That(Geometry.SegmentHitsCircle(center, new Vec2(100f, 0f), center, 10f, out t), Is.True);
            Assert.AreEqual(0f, t);
            Assert.That(Geometry.SegmentHitsCircle(Vec2.Zero, new Vec2(39f, 0f), center, 10f, out _), Is.False);
            Assert.That(Geometry.SegmentHitsCircle(new Vec2(0f, 11f), new Vec2(100f, 11f), center, 10f, out _), Is.False);
            Assert.That(Geometry.SegmentHitsCircle(new Vec2(70f, 0f), new Vec2(100f, 0f), center, 10f, out _), Is.False);
            Assert.That(Geometry.SegmentHitsCircle(Vec2.Zero, Vec2.Zero, center, 10f, out _), Is.False);
        }

        [TestCase(50f, 0f, true)]
        [TestCase(50f, 49f, true)]
        [TestCase(50f, 51f, false)]
        [TestCase(101f, 0f, false)]
        [TestCase(-10f, 0f, false)]
        [TestCase(0f, 0f, true)]
        public void PointInCone(float x, float y, bool expected)
        {
            Assert.AreEqual(expected, Geometry.PointInCone(Vec2.Zero, new Vec2(3f, 0f), MathF.PI / 4f, 100f, new Vec2(x, y)));
        }

        [Test]
        public void MathUtilBehavesAtTheEdges()
        {
            Assert.AreEqual(10f, MathUtil.Approach(9f, 10f, 5f));
            Assert.AreEqual(4f, MathUtil.Approach(9f, 0f, 5f));
            Assert.That(MathUtil.WrapAngle(3f * MathF.PI / 2f), Is.EqualTo(-MathF.PI / 2f).Within(Tiny));
            Assert.That(MathUtil.WrapAngle(-3f * MathF.PI / 2f), Is.EqualTo(MathF.PI / 2f).Within(Tiny));
            Assert.AreEqual(0.5f, MathUtil.SmoothStep(0f, 2f, 1f));
            Assert.AreEqual(1f, MathUtil.SmoothStep(0f, 2f, 9f));
            Assert.AreEqual(3, MathUtil.Clamp(7, 1, 3));
        }

        [Test]
        public void RectEdgesBelongToOneTileOnly()
        {
            var left = new RectF(0f, 0f, 48f, 48f);
            var right = new RectF(48f, 0f, 48f, 48f);
            Assert.That(left.Contains(new Vec2(48f, 5f)), Is.False);
            Assert.That(right.Contains(new Vec2(48f, 5f)), Is.True);
            Assert.That(left.Overlaps(right), Is.False);
            Assert.That(left.Inflate(1f).Overlaps(right), Is.True);
            Assert.AreEqual(new Vec2(24f, 24f), left.Center);
        }

        [Test]
        public void CommandLimitsMoveToLengthOne()
        {
            var fast = new PlayerCommand(new Vec2(3f, 4f), new Vec2(500f, 300f), true, Buttons.Fire | Buttons.Sneak, Buttons.Fire);
            Assert.That(fast.Move.Length, Is.EqualTo(1f).Within(Tiny));
            Assert.AreEqual(new Vec2(500f, 300f), fast.Aim);
            var slow = new PlayerCommand(new Vec2(0.3f, 0f), Vec2.Zero, false, Buttons.None, Buttons.None);
            Assert.AreEqual(new Vec2(0.3f, 0f), slow.Move);
            Assert.AreEqual(Buttons.Fire, new TickInput(slow, fast).Second.Pressed);
        }
    }
}
