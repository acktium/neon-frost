using System.Collections.Generic;
using System.Linq;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft die Stadt hinter den Menüs: alles da, lückenlos, sie wandert und bleibt im Bild.</summary>
    public sealed class BackdropTests
    {
        private static readonly string[] Rows = { "far", "middle", "near", "front" };

        [Test]
        public void TitleSelectAndStatisticsShowTheWholeCity()
        {
            var game = new AppDriver();
            CheckCity(game, "Titel");
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Screen, Is.InstanceOf<SelectScreen>());
            CheckCity(game, "Heldenwahl");
            game.Tap(GameKey.Escape);
            game.Choose(3);
            Assert.That(game.App.Screen, Is.InstanceOf<StatisticsScreen>());
            CheckCity(game, "Statistik");
        }

        [Test]
        public void TheCityDriftsWithoutGapsAndStaysInThePicture()
        {
            var game = new AppDriver();
            var places = new HashSet<float>();
            for (int i = 0; i < 50; i++)
            {
                game.Wait(2f);
                CheckCity(game, "nach " + i * 2 + " s");
                TextTests.Check(game.App.Frame.Ui, "Titel");
                places.Add(Row(game, "near").Max(item => item.Rect.Width));
                places.Add(Row(game, "near").Single(item => item.Rect.Width > 1000f).Rect.X);
            }

            Assert.That(places.Count, Is.GreaterThan(20), "Die Häuser wandern.");
        }

        [Test]
        public void SnowFallsAndTheTowerLightBlinks()
        {
            var game = new AppDriver();
            UiItem[] before = Flakes(game);
            Assert.That(before.Length, Is.GreaterThan(40));
            var lights = new HashSet<Rgba>();
            for (int i = 0; i < 60; i++)
            {
                lights.Add(game.App.Frame.Ui.First(item => item.Image.Key == "fx/light_radial").Color);
                game.Frame();
            }

            UiItem[] after = Flakes(game);
            Assert.That(after.Length, Is.EqualTo(before.Length));
            Assert.That(after.Where((flake, i) => flake.Rect.Y > before[i].Rect.Y).Count(), Is.GreaterThan(before.Length * 3 / 4));
            Assert.That(lights.Count, Is.GreaterThan(5));
        }

        // Flocken sind die kleinen quadratischen Flächen.
        private static UiItem[] Flakes(AppDriver game)
        {
            return game.App.Frame.Ui.Where(item => item.Kind == UiKind.Panel && item.Rect.Width <= 3f
                && item.Rect.Width == item.Rect.Height).ToArray();
        }

        private static UiItem[] Row(AppDriver game, string row)
        {
            return game.App.Frame.Ui.Where(item => item.Kind == UiKind.Sprite
                && item.Image.Key.StartsWith("ui/skyline_" + row + "_") && !item.Image.Key.Contains("_lit")).ToArray();
        }

        private static void CheckCity(AppDriver game, string where)
        {
            string[] shown = game.App.Frame.Ui.Where(item => item.Kind == UiKind.Sprite).Select(item => item.Image.Key).ToArray();
            Assert.That(shown, Does.Contain("ui/skyline_sky").And.Contain("ui/skyline_tower").And.Contain("ui/skyline_tower_top"), where);
            foreach (string row in Rows)
            {
                float end = 0f;
                foreach (UiItem piece in Row(game, row))
                {
                    Assert.That(piece.Rect.Left, Is.EqualTo(end).Within(0.01f), where + ": Lücke in " + row);
                    end = piece.Rect.Right;
                }

                Assert.That(end, Is.EqualTo(ViewPlan.LogicalWidth).Within(0.01f), where + ": " + row);
            }
        }
    }
}
