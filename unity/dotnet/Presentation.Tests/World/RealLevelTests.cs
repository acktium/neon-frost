using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Tests.Content;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft das Bild an den echten Karten: jedes Bild vorhanden, Lichtbudget, Teilung, Regeln aus den Inhalten.</summary>
    public sealed class RealLevelTests
    {
        private const float FrameSeconds = 1f / 60f;

        [Test]
        public void EveryPictureOfEveryLevelExistsAndLampsStayInBudget()
        {
            var shown = new HashSet<string>();
            foreach (LevelDef level in TestContent.Real.Levels.All)
            {
                GameApp app = Create(level.Floor, level.Id);
                app.Settings.Set("screen", "split");
                for (int i = 0; i < 3; i++)
                {
                    app.Update(new RawInput(), FrameSeconds);
                }

                Assert.That(app.Sprites.Missing, Is.Empty, level.Id);
                for (int i = 0; i < app.Frame.ViewCount; i++)
                {
                    Assert.That(app.Frame.View(i).Lights.Count, Is.LessThan(LightPainter.SharedLampBudget * 2), level.Id);
                    shown.UnionWith(app.Frame.View(i).Sprites.Select(draw => draw.Sprite.Key));
                }
            }

            Assert.That(shown.Count, Is.GreaterThan(100));
            Assert.That(string.Join(", ", shown.Where(key => !HasFile(key))), Is.Empty);
        }

        [Test]
        public void AtBlendZeroBothHalvesWouldShowTheSameWorld()
        {
            GameApp app = Create(1, "");
            var raw = new RawInput();
            app.Update(raw, FrameSeconds);
            Assert.That(app.Frame.ViewCount, Is.EqualTo(1));
            app.Settings.Set("screen", "split");
            bool sawStart = false;
            for (int i = 0; i < 240; i++)
            {
                app.Update(raw, 0.001f);
                FramePlan plan = app.Frame;
                if (plan.ViewCount == 2 && plan.SplitBlend < 0.0005f)
                {
                    sawStart = true;
                    ViewPlan first = plan.View(0);
                    ViewPlan second = plan.View(1);
                    Assert.That(second.Zoom, Is.EqualTo(first.Zoom).Within(0.001f));
                    var middle = new Vec2(ViewPlan.LogicalWidth * 0.5f, ViewPlan.LogicalHeight * 0.5f);
                    Assert.That(Vec2.Distance(first.LogicalToWorld(middle), second.LogicalToWorld(middle)), Is.LessThan(0.6f));
                    Assert.That(second.Ambient.R, Is.EqualTo(first.Ambient.R));
                }
            }

            Assert.That(sawStart, Is.True);
        }

        [Test]
        public void CameraAndSplitRulesComeFromTheContent()
        {
            var content = TestContent.Real;
            CameraRules camera = TunedRules.Camera(content);
            SplitRules split = TunedRules.Split(content);
            Assert.That(camera.FitWidth, Is.EqualTo(content.Tuning.Camera.FitWidth));
            Assert.That(camera.ZoomSteps.Length, Is.EqualTo(content.Options["zoom"].Choices.Count));
            Assert.That(camera.ZoomSteps, Is.Ordered);
            Assert.That(split.SplitWidth, Is.EqualTo(content.Tuning.Split.SplitWidth));
            Assert.That(split.FastBlendSeconds, Is.LessThan(split.SlowBlendSeconds));
        }

        private static GameApp Create(int floor, string level)
        {
            return new GameApp(TestContent.Real, new MemorySaveStore(), null,
                new StartOptions { Seed = 3, StartFloor = floor, Level = level, SkipsMenus = true });
        }

        private static bool HasFile(string key)
        {
            return File.Exists(Path.Combine(RealContent.ContentFolder, "sprites", key + ".png"));
        }
    }
}
