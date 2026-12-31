using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Math;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Tests.Ui;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Integration
{
    /// <summary>Prüft das ganze Spiel mit den echten Inhalten: vom Titel in die Partie, dann drücken beide irgendetwas.</summary>
    public sealed class WholeGameTests
    {
        private const int Frames = 600;

        [TestCase(1UL)]
        [TestCase(2UL)]
        [TestCase(3UL)]
        public void RandomInputNeverBreaksTheGameOrEmptiesTheScreen(ulong inputSeed)
        {
            var driver = new AppDriver(content: TestContent.Real);
            CheckPicture(driver, 0);
            driver.StartRun();
            Assert.That(driver.Session, Is.Not.Null, "Der Weg vom Titel führt nicht in die Partie.");
            var rng = new Rng(inputSeed);
            GameKey[] keys = Enum.GetValues(typeof(GameKey)).Cast<GameKey>().ToArray();
            PadButtons[] buttons = Enum.GetValues(typeof(PadButtons)).Cast<PadButtons>().ToArray();
            int longest = 0;
            for (int frame = 1; frame <= Frames; frame++)
            {
                if (frame % 5 == 0)
                {
                    Shuffle(driver.Raw, rng, keys, buttons);
                }

                driver.Frame();
                CheckPicture(driver, frame);

                // Der Zufall darf auch ins Hauptmenü zurückgehen; dann gibt es am Ende keine Partie mehr.
                longest = Math.Max(longest, driver.Session?.Floor.Tick ?? 0);
            }

            Assert.That(longest, Is.GreaterThan(Frames / 10), "Die Partie lief kaum.");
        }

        private static void Shuffle(RawInput raw, Rng rng, IReadOnlyList<GameKey> keys, IReadOnlyList<PadButtons> buttons)
        {
            foreach (GameKey key in keys)
            {
                raw.Keys.Set(key, rng.Chance(0.06f));
            }

            raw.Mouse = rng.Chance(0.4f) ? MouseButtons.Left : MouseButtons.None;
            raw.MouseLogical = new Vec2(rng.Range(0f, ViewPlan.LogicalWidth), rng.Range(0f, ViewPlan.LogicalHeight));
            raw.Wheel = rng.RangeInt(-1, 2);
            ref RawGamepad pad = ref raw.Pad(0);
            pad.LeftStick = Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi)) * rng.Range(0f, 1f);
            pad.RightStick = Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi)) * rng.Range(0f, 1f);
            pad.RightTrigger = rng.Range(0f, 1f);
            pad.Buttons = rng.Chance(0.4f) ? buttons[rng.RangeInt(0, buttons.Count)] : PadButtons.None;
        }

        private static void CheckPicture(AppDriver driver, int frame)
        {
            FramePlan plan = driver.App.Frame;
            bool showsWorld = plan.ViewCount > 0 && plan.View(0).Sprites.Count > 0;
            Assert.That(showsWorld || plan.Ui.Count > 0, Is.True, "Bild " + frame + " ist leer.");
        }
    }
}
