using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Frame;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft Kamerafahrt, Zoom, Kartengrenzen und den Übergang zwischen gemeinsamem und geteiltem Bild.</summary>
    public sealed class CameraDirectorTests
    {
        private const float Dt = 1f / 60f;
        private const float Speed = 265f;

        private CameraRules _rules;
        private SplitOptions _options;
        private CameraDirector _camera;
        private FramePlan _plan;
        private CameraInput _input;

        [SetUp]
        public void SetUp()
        {
            _rules = new CameraRules();
            _options = new SplitOptions();
            _camera = new CameraDirector(_rules, new SplitDirector(new SplitRules()));
            _plan = new FramePlan();
            _input = new CameraInput { ChosenZoom = 1.35f, MapBounds = new RectF(0f, 0f, 6000f, 4000f) };
            Place(new Vec2(3000f, 2000f), new Vec2(3000f, 2000f));
        }

        [TestCase(SplitAxis.SideBySide)]
        [TestCase(SplitAxis.Stacked)]
        public void HalvesShowSharedPictureAtBlendZero(SplitAxis axis)
        {
            // Zwei gleiche Kameras; eine teilt mit fast endlos langem Übergang, also Blend praktisch 0.
            var slow = new SplitRules { NormalBlendSeconds = 1e9f };
            _options.Axis = axis;
            var splitting = new CameraDirector(_rules, new SplitDirector(slow));
            var never = new SplitOptions { Mode = SplitMode.Never };
            var shared = new CameraDirector(new CameraRules { FitWidth = 100f, FitHeight = 100f }, new SplitDirector(slow));
            Place(new Vec2(2500f, 2000f), new Vec2(3400f, 2100f));
            splitting.Update(_input, _options, Dt);
            shared.Update(_input, never, Dt);
            var expected = new FramePlan();
            splitting.Fill(_plan);
            shared.Fill(expected);

            Assert.That(_plan.ViewCount, Is.EqualTo(2));
            Assert.That(expected.ViewCount, Is.EqualTo(1));
            Assert.That(_plan.SplitBlend, Is.EqualTo(0f).Within(1e-6f));
            foreach (float x in new[] { 0f, 300f, 639f, 641f, 1280f })
            {
                foreach (float y in new[] { 0f, 200f, 359f, 361f, 720f })
                {
                    var point = new Vec2(x, y);
                    ViewPlan half = _plan.View(axis == SplitAxis.SideBySide ? (x < 640f ? 0 : 1) : (y < 360f ? 0 : 1));
                    Vec2 difference = half.LogicalToWorld(point) - expected.View(0).LogicalToWorld(point);
                    Assert.That(difference.Length, Is.LessThan(0.01f), point.ToString());
                }
            }
        }

        [TestCase(BlendSpeed.Fast)]
        [TestCase(BlendSpeed.Normal)]
        [TestCase(BlendSpeed.Slow)]
        public void NoJumpWhileSplittingAndMerging(BlendSpeed blend)
        {
            _options.Blend = blend;
            Settle();
            Vec2[] last = SamplePoints();
            int changes = 0;
            int lastCount = _plan.ViewCount;
            for (int i = 0; i < 60 * 14; i++)
            {
                // Vier Sekunden auseinander, dann wieder zusammen.
                float direction = i < 60 * 4 ? 1f : _input.Second.Position.X > _input.First.Position.X + 60f ? -1f : 0f;
                Walk(ref _input.First, new Vec2(-direction * Speed, 0f));
                Walk(ref _input.Second, new Vec2(direction * Speed, 0f));
                Step();
                Vec2[] now = SamplePoints();
                for (int p = 0; p < now.Length; p++)
                {
                    // Grenze in logischen Bildpixeln je Bild; gemessen: der schnellste Übergang gleitet höchstens 23,1.
                    float moved = Vec2.Distance(now[p], last[p]) * _plan.View(0).Zoom;
                    Assert.That(moved, Is.LessThan(blend == BlendSpeed.Fast ? 25f : 18f), "Bild " + i + ", Punkt " + p);
                }

                changes += _plan.ViewCount != lastCount ? 1 : 0;
                lastCount = _plan.ViewCount;
                last = now;
            }

            Assert.That(changes, Is.EqualTo(2), "einmal teilen, einmal vereinen");
        }

        [Test]
        public void OwnHalfCentersBrotherWithAimLead()
        {
            Place(new Vec2(1500f, 2000f), new Vec2(4500f, 2000f));
            _input.First.AimDirection = new Vec2(0f, -1f);
            Settle();
            Assert.That(_plan.SplitBlend, Is.EqualTo(1f));
            Assert.That(Vec2.Distance(_plan.ViewOf(0).Center, new Vec2(1500f, 2000f - 20f - 30f)), Is.LessThan(0.5f));
            Assert.That(Vec2.Distance(_plan.ViewOf(1).Center, new Vec2(4500f, 1980f)), Is.LessThan(0.5f));
            Assert.That(_plan.ViewOf(0).Zoom, Is.EqualTo(1.2f).Within(0.001f), "eine Stufe weiter weg");
        }

        [Test]
        public void SharedPictureNeverLeavesMapMargins()
        {
            foreach (Vec2 corner in new[] { new Vec2(0f, 0f), new Vec2(6000f, 0f), new Vec2(0f, 4000f), new Vec2(6000f, 4000f) })
            {
                Place(corner, corner);
                _camera.Reset();
                Step();
                AssertInsideMap(_plan.View(0));
            }
        }

        [Test]
        public void HalvesNeverLeaveMapMargins()
        {
            Place(new Vec2(10f, 10f), new Vec2(5990f, 3990f));
            for (int i = 0; i < 200; i++)
            {
                Step();
                for (int v = 0; v < _plan.ViewCount; v++)
                {
                    AssertInsideMap(_plan.View(v));
                }
            }

            Assert.That(_plan.ViewCount, Is.EqualTo(2));
        }

        [Test]
        public void SmallMapIsCentered()
        {
            _input.MapBounds = new RectF(0f, 0f, 300f, 200f);
            Place(new Vec2(20f, 20f), new Vec2(40f, 20f));
            Step();
            Assert.That(_plan.View(0).Center.X, Is.EqualTo(150f).Within(0.01f));
        }

        [Test]
        public void FollowingDoesNotDependOnFrameRate()
        {
            Vec2 slow = CenterAfterMove(30);
            Vec2 fast = CenterAfterMove(144);
            Assert.That(Vec2.Distance(slow, fast), Is.LessThan(3f));
        }

        [Test]
        public void SmallStepsBarelyMoveThePicture()
        {
            Settle();
            float before = _plan.View(0).Center.X;
            Place(new Vec2(3010f, 2000f), new Vec2(3010f, 2000f));
            Step();
            Assert.That(_plan.View(0).Center.X - before, Is.GreaterThan(0f).And.LessThan(0.5f));
        }

        [Test]
        public void BossFightOpensZoomBeforeSplitting()
        {
            _input.BossFight = true;
            Place(new Vec2(2600f, 2000f), new Vec2(3500f, 2000f));
            Settle();
            Assert.That(_plan.ViewCount, Is.EqualTo(1), "900 px passen bei Zoom 1 noch in ein Bild");
            Assert.That(_plan.View(0).Zoom, Is.EqualTo(1f).Within(0.001f));
            Place(new Vec2(2400f, 2000f), new Vec2(3600f, 2000f));
            Settle();
            Assert.That(_plan.ViewCount, Is.EqualTo(2));
        }

        [Test]
        public void NeverModeOpensZoomAndStaysShared()
        {
            _options.Mode = SplitMode.Never;
            Place(new Vec2(2700f, 2000f), new Vec2(3340f, 2000f));
            Settle();
            Assert.That(_plan.ViewCount, Is.EqualTo(1));
            Assert.That(_plan.View(0).Zoom, Is.EqualTo(1.2f).Within(0.001f));
            Place(new Vec2(1000f, 2000f), new Vec2(5000f, 2000f));
            Settle();
            Assert.That(_plan.ViewCount, Is.EqualTo(1));
            Assert.That(_plan.View(0).Zoom, Is.EqualTo(1f).Within(0.001f), "nie unter die weiteste Stufe");
        }

        [Test]
        public void ZoomChangeGlidesAlsoWhileSplit()
        {
            Place(new Vec2(1500f, 2000f), new Vec2(4500f, 2000f));
            Settle();
            float last = _plan.View(0).Zoom;
            _input.ChosenZoom = 1.7f;
            for (int i = 0; i < 120; i++)
            {
                Step();
                Assert.That(MathF.Abs(_plan.View(0).Zoom - last), Is.LessThan(0.06f));
                last = _plan.View(0).Zoom;
            }

            Assert.That(last, Is.EqualTo(1.5f).Within(0.001f));
        }

        [Test]
        public void ZoomStepsStopAtEndsAndCycleWraps()
        {
            Assert.That(_rules.StepZoom(1.35f, 1), Is.EqualTo(1.5f));
            Assert.That(_rules.StepZoom(1.7f, 1), Is.EqualTo(1.7f));
            Assert.That(_rules.StepZoom(1f, -1), Is.EqualTo(1f));
            Assert.That(_rules.CycleZoom(1.7f), Is.EqualTo(1f));
            Assert.That(_rules.ZoomOut(1.35f, 2), Is.EqualTo(1f));
            Assert.That(_rules.ZoomOut(1.35f, 0), Is.EqualTo(1.35f));
        }

        [Test]
        public void ShakeIsCappedSeparateFromCenterAndFades()
        {
            Settle();
            Vec2 calm = _plan.View(0).Center;
            for (int i = 0; i < 20; i++)
            {
                _camera.Shake.Shake(50f, new Vec2(1f, 0f));
                Assert.That(_camera.Shake.Offset.Length, Is.LessThanOrEqualTo(4.5f + 7f * 1.4143f));
                Step();
                Assert.That(Vec2.Distance(_plan.View(0).Center, calm), Is.LessThan(0.01f), "Zielen darf nicht wackeln");
            }

            Assert.That(_plan.View(0).ShakeOffset, Is.Not.EqualTo(Vec2.Zero));
            Settle();
            Assert.That(_plan.View(0).ShakeOffset.Length, Is.LessThan(0.001f));
            _camera.Shake.Comfort = 0f;
            _camera.Shake.Shake(50f, new Vec2(1f, 0f));
            Assert.That(_camera.Shake.Offset.Length, Is.LessThan(0.001f));
        }

        private Vec2 CenterAfterMove(int framesPerSecond)
        {
            Place(new Vec2(3000f, 2000f), new Vec2(3000f, 2000f));
            _camera.Reset();
            _camera.Update(_input, _options, 1f / framesPerSecond);
            Place(new Vec2(3200f, 2000f), new Vec2(3200f, 2000f));
            for (int i = 0; i < framesPerSecond / 2; i++)
            {
                _camera.Update(_input, _options, 1f / framesPerSecond);
            }

            _camera.Fill(_plan);
            return _plan.View(0).Center;
        }

        private void AssertInsideMap(ViewPlan view)
        {
            const float tolerance = 0.01f;
            RectF seen = view.VisibleWorld;
            RectF map = _input.MapBounds;
            Assert.That(seen.Left, Is.GreaterThanOrEqualTo(map.Left - 16f / view.Zoom - tolerance));
            Assert.That(seen.Right, Is.LessThanOrEqualTo(map.Right + 16f / view.Zoom + tolerance));
            Assert.That(seen.Top, Is.GreaterThanOrEqualTo(map.Top - 48f / view.Zoom - tolerance));
            Assert.That(seen.Bottom, Is.LessThanOrEqualTo(map.Bottom + 64f / view.Zoom + tolerance));
        }

        // Welche Weltpunkte liegen unter fünf festen Bildpunkten? Springt einer, sieht der Spieler einen Sprung.
        private Vec2[] SamplePoints()
        {
            var points = new[]
            {
                new Vec2(10f, 10f), new Vec2(320f, 360f), new Vec2(630f, 360f), new Vec2(650f, 360f), new Vec2(1270f, 710f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                ViewPlan view = _plan.View(_plan.ViewCount == 2 && points[i].X >= 640f ? 1 : 0);
                points[i] = view.LogicalToWorld(points[i]);
            }

            return points;
        }

        private static void Walk(ref CameraSubject subject, Vec2 velocity)
        {
            subject.Velocity = velocity;
            subject.Position += velocity * Dt;
        }

        private void Place(Vec2 first, Vec2 second)
        {
            _input.First = new CameraSubject { Position = first };
            _input.Second = new CameraSubject { Position = second };
        }

        private void Settle()
        {
            for (int i = 0; i < 60 * 8; i++)
            {
                Step();
            }
        }

        private void Step()
        {
            _camera.Update(_input, _options, Dt);
            _plan.Clear();
            _camera.Fill(_plan);
        }
    }
}
