using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft, dass jeder Druck genau einen Simulationsschritt erreicht und die Maus richtig in die Welt zeigt.</summary>
    public sealed class CommandLatchTests
    {
        private CommandLatch _latch;
        private ViewPlan _view;

        [SetUp]
        public void SetUp()
        {
            _latch = new CommandLatch();
            _view = new ViewPlan { Center = new Vec2(1000f, 500f), Zoom = 2f };
        }

        [Test]
        public void PressInFrameWithoutStepIsDeliveredExactlyOnce()
        {
            Collect(Buttons.Dodge, Buttons.Dodge);
            Collect(Buttons.None, Buttons.None);
            PlayerCommand first = _latch.Take();
            PlayerCommand second = _latch.Take();
            Assert.That(first.Pressed, Is.EqualTo(Buttons.Dodge));
            Assert.That(first.Held, Is.EqualTo(Buttons.None));
            Assert.That(second.Pressed, Is.EqualTo(Buttons.None));
        }

        [Test]
        public void SeveralStepsInOneFrameShareHeldButNotPressed()
        {
            Collect(Buttons.Fire, Buttons.Fire);
            Assert.That(_latch.Take().Pressed, Is.EqualTo(Buttons.Fire));
            PlayerCommand next = _latch.Take();
            Assert.That(next.Pressed, Is.EqualTo(Buttons.None));
            Assert.That(next.Held, Is.EqualTo(Buttons.Fire));
        }

        [Test]
        public void PressesFromDifferentFramesArriveTogether()
        {
            Collect(Buttons.Fire, Buttons.Fire);
            Collect(Buttons.Fire | Buttons.Melee, Buttons.Melee);
            Assert.That(_latch.Take().Pressed, Is.EqualTo(Buttons.Fire | Buttons.Melee));
        }

        [Test]
        public void WheelGivesOneStepPerNotch()
        {
            Collect(Buttons.None, Buttons.None, 2);
            Assert.That(_latch.Take().Pressed, Is.EqualTo(Buttons.NextItem));
            Assert.That(_latch.Take().Pressed, Is.EqualTo(Buttons.NextItem));
            Assert.That(_latch.Take().Pressed, Is.EqualTo(Buttons.None));
            Collect(Buttons.None, Buttons.None, -1);
            Assert.That(_latch.Take().Pressed, Is.EqualTo(Buttons.PrevItem));
        }

        [Test]
        public void ClearForgetsWaitingPresses()
        {
            Collect(Buttons.Fire, Buttons.Fire, 3);
            _latch.Clear();
            Assert.That(_latch.Take().Pressed | _latch.Take().Held, Is.EqualTo(Buttons.None));
        }

        [Test]
        public void MousePointBecomesWorldPointAndStickStaysDirection()
        {
            _latch.Collect(new BrotherInput(Vec2.Zero, AimKind.ScreenPoint, new Vec2(740f, 360f), 0, 0, 0), _view);
            PlayerCommand mouse = _latch.Take();
            Assert.That(mouse.AimIsPoint, Is.True);
            Assert.That(mouse.Aim, Is.EqualTo(new Vec2(1050f, 500f)));
            _latch.Collect(new BrotherInput(Vec2.Zero, AimKind.Direction, new Vec2(0f, 1f), 0, 0, 0), _view);
            PlayerCommand stick = _latch.Take();
            Assert.That(stick.AimIsPoint, Is.False);
            Assert.That(stick.Aim, Is.EqualTo(new Vec2(0f, 1f)));
        }

        [Test]
        public void MouseUsesOwnHalfEvenBeyondTheDivider()
        {
            var plan = new FramePlan { ViewCount = 2 };
            SetHalf(plan.View(0), 0f, 1, new Vec2(100f, 0f));
            SetHalf(plan.View(1), 0.5f, 0, new Vec2(9000f, 0f));
            Assert.That(ScreenToWorld.Convert(plan, 1, new Vec2(320f, 360f)), Is.EqualTo(new Vec2(100f, 0f)));
            Assert.That(ScreenToWorld.Convert(plan, 0, new Vec2(960f, 360f)), Is.EqualTo(new Vec2(9000f, 0f)));
            Assert.That(ScreenToWorld.Convert(plan, 1, new Vec2(960f, 360f)), Is.EqualTo(new Vec2(740f, 0f)));
        }

        private static void SetHalf(ViewPlan view, float left, int brother, Vec2 center)
        {
            view.Screen = new RectF(left, 0f, 0.5f, 1f);
            view.Brother = brother;
            view.Center = center;
        }

        private void Collect(Buttons held, Buttons pressed, int itemSteps = 0)
        {
            _latch.Collect(new BrotherInput(Vec2.Zero, AimKind.None, Vec2.Zero, held, pressed, itemSteps), _view);
        }
    }
}
