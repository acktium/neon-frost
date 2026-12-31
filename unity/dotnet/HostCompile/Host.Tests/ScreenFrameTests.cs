using NeonFrost.Core.Math;
using NUnit.Framework;

namespace NeonFrost.Host.Tests
{
    /// <summary>Lage des Spielbilds im Fenster: Maus und Kameras müssen dieselbe Rechnung benutzen.</summary>
    public sealed class ScreenFrameTests
    {
        private const float Tolerance = 0.001f;

        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(2560, 1440)]
        public void WidescreenIsFilled(int width, int height)
        {
            var frame = new ScreenFrame(width, height);

            Assert.That(frame.FillsScreen, Is.True);
            Vec2 corner = frame.ToLogical(new Vec2(width, height));
            Assert.That(corner.X, Is.EqualTo(1280f).Within(Tolerance));
            Assert.That(corner.Y, Is.EqualTo(720f).Within(Tolerance));
        }

        [TestCase(3440, 1440)]
        [TestCase(1920, 1200)]
        public void OtherShapesKeepThePictureCentredAndUndistorted(int width, int height)
        {
            var frame = new ScreenFrame(width, height);
            Vec2 middle = frame.ToLogical(new Vec2(width * 0.5f, height * 0.5f));
            RectF view = frame.ToViewport(new RectF(0f, 0f, 1f, 1f));

            Assert.That(frame.FillsScreen, Is.False);
            Assert.That(middle.X, Is.EqualTo(640f).Within(Tolerance));
            Assert.That(middle.Y, Is.EqualTo(360f).Within(Tolerance));
            Assert.That(view.Width * width / (view.Height * height), Is.EqualTo(16f / 9f).Within(Tolerance));
        }

        [Test]
        public void UpperHalfOfThePictureIsTheUpperHalfOfTheViewport()
        {
            RectF upper = new ScreenFrame(1280, 720).ToViewport(new RectF(0f, 0f, 1f, 0.5f));

            Assert.That(upper.Y, Is.EqualTo(0.5f).Within(Tolerance), "Unity zählt von unten.");
            Assert.That(upper.Height, Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void MinimizedWindowGivesFiniteNumbers()
        {
            Vec2 point = new ScreenFrame(0, 0).ToLogical(new Vec2(0f, 0f));

            Assert.That(float.IsNaN(point.X) || float.IsInfinity(point.X), Is.False);
        }
    }
}
