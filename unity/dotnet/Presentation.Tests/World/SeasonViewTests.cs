using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft das Bild je Jahreszeit: kein Schnee außerhalb des Winters, keine neue Fassung im Winter, wenige Blätter.</summary>
    public sealed class SeasonViewTests
    {
        private const string Folder = "season/";

        [Test]
        public void OutsideWinterNothingSnowyIsDrawn([Range(2, 7)] int floor)
        {
            GameApp app = Play(floor, "journey");
            Season season = app.Session.Floor.Season;
            Assert.That(season, Is.Not.EqualTo(Season.Winter));
            foreach (string key in KeysOf(app))
            {
                Assert.That(key, Does.Not.Contain("snow_edge"));
                Assert.That(SeasonArt.TryFind(app.Sprites, season, key, out SpriteRef own), key);
                Assert.That(own.Key, Is.EqualTo(key), "Davon gibt es eine Fassung ohne Schnee.");
            }

            Assert.That(app.Frame.View(0).Weather.Snow, Is.Zero);
        }

        [Test]
        public void AlwaysWinterDrawsNoOtherSeason([Range(2, 7)] int floor)
        {
            GameApp app = Play(floor, "winter");
            Assert.That(KeysOf(app).Where(key => key.StartsWith(Folder, System.StringComparison.Ordinal)), Is.Empty);
            Assert.That(app.Frame.View(0).Weather.Warmth, Is.Zero);
        }

        [Test]
        public void WinterLooksAsBeforeTheJourney()
        {
            SceneSeason winter = TestContent.Real.Tuning.Scene.Seasons.Of(Season.Winter);
            Assert.That(winter.Tint, Is.EqualTo(new[] { 0.94f, 0.99f, 1.08f }));
            Assert.That(winter.Warmth, Is.Zero);
            Assert.That(winter.StringFactor, Is.EqualTo(1f));
        }

        [Test]
        public void LeavesStayFewAndBelowTheFigures()
        {
            GameApp app = Play(4, "journey");
            app.Session.Floor.Weather.Leaves = 1f;
            app.Update(new RawInput(), 0.0001f);
            SpriteDraw[] leaves = app.Frame.View(0).Sprites.Where(draw => draw.Sprite.Key != null && draw.Sprite.Key.Contains("/fx/leaf_"))
                .ToArray();
            Assert.That(leaves.Length, Is.InRange(5, 60));
            Assert.That(leaves.All(draw => draw.Layer == SpriteLayer.Decal));
        }

        [Test]
        public void EverySeasonHasATreeAndSlipperyGround()
        {
            GameApp app = Play(1, "journey");
            foreach (Season season in new[] { Season.Spring, Season.Summer, Season.Autumn })
            {
                foreach (string key in new[] { "props/xmas_tree_0", "props/snowman_0", "tiles/common/snow_0", "tiles/common/ice_0" })
                {
                    Assert.That(SeasonArt.Find(app.Sprites, season, key).Key, Does.StartWith(Folder), season + ": " + key);
                }
            }
        }

        [TestCase(1, "props/xmas_tree_0")]
        [TestCase(2, "season/spring/props/xmas_tree_0")]
        [TestCase(3, "season/summer/props/xmas_tree_0")]
        [TestCase(4, "season/autumn/props/xmas_tree_0")]
        public void TheCampfireBurnsInTheSeasonOfTheFloorJustDone(int floor, string tree)
        {
            GameApp app = Play(floor, "journey");
            app.Session.Floor.Outcome = FloorOutcome.Completed;
            for (int i = 0; i < 60; i++)
            {
                app.Update(new RawInput(), 1f / 60f);
            }

            Assert.That(app.Screen, Is.InstanceOf<RestScreen>());
            Assert.That(app.Frame.Ui.Count(item => item.Image.Key == tree), Is.EqualTo(1));
        }

        private static GameApp Play(int floor, string seasons)
        {
            var settings = new AppSettings(TestContent.Real);
            settings.Set("seasons", seasons);
            var app = new GameApp(TestContent.Real, new MemorySaveStore(), settings,
                new StartOptions { Seed = 3, StartFloor = floor, SkipsMenus = true });
            for (int i = 0; i < 30; i++)
            {
                app.Update(new RawInput(), 1f / 60f);
            }

            return app;
        }

        private static IEnumerable<string> KeysOf(GameApp app)
        {
            return app.Frame.View(0).Sprites.Select(draw => draw.Sprite.Key).Where(key => !string.IsNullOrEmpty(key)).Distinct();
        }
    }
}
