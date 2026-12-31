using NeonFrost.Core.Math;
using NeonFrost.Presentation.Camera;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft Schwellen, Hysterese, Mindestzeiten und Seitenwahl des geteilten Bildes (W-01, W-40).</summary>
    public sealed class SplitDirectorTests
    {
        private const float Dt = 1f / 60f;
        private const float Width = 1000f;
        private const float Height = 600f;

        private SplitDirector _split;
        private SplitOptions _options;

        [SetUp]
        public void SetUp()
        {
            _options = new SplitOptions();
            _split = new SplitDirector(new SplitRules());
            _split.Reset(_options);
        }

        [TestCase(0.79f, 0f, false)]
        [TestCase(0.81f, 0f, true)]
        [TestCase(0f, 0.61f, false)]
        [TestCase(0f, 0.63f, true)]
        public void SplitsAboveThreshold(float x, float y, bool expected)
        {
            Step(x, y);
            Assert.That(_split.WantsSplit, Is.EqualTo(expected));
        }

        [TestCase(0.49f, 0.33f, false)]
        [TestCase(0.51f, 0f, true)]
        [TestCase(0f, 0.35f, true)]
        public void MergesOnlyWhenBothDistancesAreSmall(float x, float y, bool stillSplit)
        {
            Run(0.95f, 0f, 3f);
            Step(x, y);
            Assert.That(_split.WantsSplit, Is.EqualTo(stillSplit));
        }

        [Test]
        public void MergeWaitsMinimumTime()
        {
            Step(0.95f, 0f);
            Run(0.1f, 0f, 2.4f);
            Assert.That(_split.WantsSplit, Is.True);
            Run(0.1f, 0f, 0.2f);
            Assert.That(_split.WantsSplit, Is.False);
        }

        [Test]
        public void SplitWaitsAfterMergeButVeryFarSplitsAtOnce()
        {
            MergeAgain();
            Run(0.85f, 0f, 2.3f);
            Assert.That(_split.WantsSplit, Is.False, "zu früh geteilt");
            Run(0.85f, 0f, 0.3f);
            Assert.That(_split.WantsSplit, Is.True, "nach der Mindestzeit nicht geteilt");

            SetUp();
            MergeAgain();
            Step(0.91f, 0f);
            Assert.That(_split.WantsSplit, Is.True, "ab 0,90 muss sofort geteilt werden");

            SetUp();
            MergeAgain();
            Step(0f, 0.79f);
            Assert.That(_split.WantsSplit, Is.True, "ab 0,78 Höhe muss sofort geteilt werden");
        }

        [TestCase(0.80f)]
        [TestCase(0.90f)]
        [TestCase(0.50f)]
        public void DoesNotFlutterAroundAThreshold(float border)
        {
            int changes = 0;
            bool last = _split.WantsSplit;
            for (int i = 0; i < 60 * 30; i++)
            {
                Step(border + (i % 2 == 0 ? 0.01f : -0.01f), 0f);
                changes += _split.WantsSplit != last ? 1 : 0;
                last = _split.WantsSplit;
            }

            Assert.That(changes, Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void ChangesAreAtLeastMinimumTimeApartUnlessInstant()
        {
            float sinceChange = 100f;
            bool last = _split.WantsSplit;
            for (int i = 0; i < 60 * 60; i++)
            {
                Step(i / 30 % 2 == 0 ? 0.85f : 0.2f, 0f);
                sinceChange += Dt;
                if (_split.WantsSplit != last)
                {
                    Assert.That(sinceChange, Is.GreaterThan(2.45f));
                    sinceChange = 0f;
                    last = _split.WantsSplit;
                }
            }

            Assert.That(sinceChange, Is.LessThan(10f), "es wurde nie gewechselt");
        }

        [Test]
        public void BossFightDelaysMergeToSixSeconds()
        {
            Step(0.95f, 0f, true);
            Run(0.1f, 0f, 5.8f, true);
            Assert.That(_split.WantsSplit, Is.True);
            Run(0.1f, 0f, 0.4f, true);
            Assert.That(_split.WantsSplit, Is.False);
        }

        [TestCase(1f, 0)]
        [TestCase(-1f, 1)]
        public void SideFollowsDirectionOfSeparation(float sign, int leftBrother)
        {
            _options.LeftBrother = 1 - leftBrother;
            Step(0.95f * sign, 0f);
            Assert.That(_split.BrotherOfHalf(0), Is.EqualTo(leftBrother));
            Assert.That(_split.BrotherOfHalf(1), Is.EqualTo(1 - leftBrother));
        }

        [TestCase(0.05f, 0.9f)]
        [TestCase(0.3f, 0.9f)]
        public void UnclearDirectionUsesSeat(float x, float y)
        {
            _options.LeftBrother = 1;
            Step(x, y);
            Assert.That(_split.WantsSplit, Is.True);
            Assert.That(_split.BrotherOfHalf(0), Is.EqualTo(1));
        }

        [Test]
        public void SidesNeverSwapWhileSplit()
        {
            Step(0.95f, 0f);
            Run(-0.95f, 0f, 5f);
            Assert.That(_split.BrotherOfHalf(0), Is.EqualTo(0));

            // Auch eine Umkehr mitten im Vereinen darf nicht tauschen.
            Run(-0.1f, 0f, 0.1f);
            Assert.That(_split.WantsSplit, Is.False);
            Assert.That(_split.ShowsHalves, Is.True);
            Step(-0.95f, 0f);
            Assert.That(_split.WantsSplit, Is.True);
            Assert.That(_split.BrotherOfHalf(0), Is.EqualTo(0));
        }

        [TestCase(BlendSpeed.Fast, 0.30f)]
        [TestCase(BlendSpeed.Normal, 0.55f)]
        [TestCase(BlendSpeed.Slow, 0.90f)]
        public void BlendTakesChosenTime(BlendSpeed speed, float seconds)
        {
            _options.Blend = speed;
            Run(0.95f, 0f, seconds - 0.05f);
            Assert.That(_split.Blend, Is.GreaterThan(0.5f).And.LessThan(1f));
            Run(0.95f, 0f, 0.1f);
            Assert.That(_split.Blend, Is.EqualTo(1f));
        }

        [Test]
        public void AlwaysModeSplitsAndFollowsSeat()
        {
            _options.Mode = SplitMode.Always;
            _options.LeftBrother = 1;
            _split.Reset(_options);
            Step(0f, 0f);
            Assert.That(_split.Blend, Is.EqualTo(1f));
            Assert.That(_split.BrotherOfHalf(0), Is.EqualTo(1));
            _options.LeftBrother = 0;
            Step(0f, 0f);
            Assert.That(_split.BrotherOfHalf(0), Is.EqualTo(0));
        }

        [Test]
        public void NeverModeKeepsRunningSplitUntilBrothersMeet()
        {
            Run(0.95f, 0f, 1f);
            _options.Mode = SplitMode.Never;
            Run(0.95f, 0f, 5f);
            Assert.That(_split.WantsSplit, Is.True);
            Step(0.2f, 0f);
            Assert.That(_split.WantsSplit, Is.False);
            Run(3f, 0f, 5f);
            Assert.That(_split.WantsSplit, Is.False);
        }

        [Test]
        public void StackedAxisGivesUpperHalfToUpperBrother()
        {
            _options.Axis = SplitAxis.Stacked;
            Step(0f, -0.9f);
            Assert.That(_split.Axis, Is.EqualTo(SplitAxis.Stacked));
            Assert.That(_split.BrotherOfHalf(0), Is.EqualTo(1));
        }

        [Test]
        public void DividerGrowsFromHeightOfTheOneWhoWalkedAway()
        {
            var input = new SplitInput
            {
                FirstPosition = new Vec2(100f, 0f), SecondPosition = new Vec2(1050f, 150f),
                ViewSize = new Vec2(Width, Height), SharedCenter = new Vec2(200f, 0f)
            };
            _split.Update(input, _options, Dt);
            Assert.That(_split.DividerOrigin, Is.EqualTo(0.75f).Within(0.001f));
        }

        private void MergeAgain()
        {
            Run(0.95f, 0f, 3f);
            Step(0.1f, 0f);
            Assert.That(_split.WantsSplit, Is.False);
        }

        private void Run(float x, float y, float seconds, bool boss = false)
        {
            int steps = (int)System.MathF.Round(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                Step(x, y, boss);
            }
        }

        // Abstand des zweiten vom ersten Bruder als Anteil der Sicht.
        private void Step(float x, float y, bool boss = false)
        {
            var second = new Vec2(x * Width, y * Height);
            var input = new SplitInput
            {
                FirstPosition = Vec2.Zero, SecondPosition = second, BossFight = boss,
                ViewSize = new Vec2(Width, Height), SharedCenter = second * 0.5f
            };
            _split.Update(input, _options, Dt);
        }
    }
}
