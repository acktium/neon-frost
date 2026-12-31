using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Math;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft die Szene am Lagerfeuer (W-37): Brüder, Feuer, Baum, Stadt und wer gerade spricht.</summary>
    public sealed class CampfireTests
    {
        private const float FireX = 640f;

        [Test]
        public void BothBrothersStandInTheSnowBesideTheFire()
        {
            AppDriver game = AtTheFire(1, "tank", "pyro");
            RectF kai = Shown(game, "chars/hero_big_tank/right_0").Rect;
            RectF milo = Shown(game, "chars/hero_small_pyro/left_0").Rect;
            RectF fire = Shown(game, "props/fire_barrel_0").Rect;
            Assert.That(fire.Center.X, Is.EqualTo(FireX).Within(1f));
            Assert.That(kai.Right, Is.LessThan(fire.Left + 1f));
            Assert.That(milo.Left, Is.GreaterThan(fire.Right - 1f));
            RectF snow = Shown(game, "ui/campfire_ground").Rect;
            Assert.That(kai.Bottom, Is.GreaterThan(snow.Top + 50f).And.LessThan(snow.Bottom));
            Shown(game, "props/xmas_tree_0");
            Shown(game, "ui/skyline_tower");
            Assert.That(game.App.Frame.Ui.Count(item => Key(item).StartsWith("ui/flame_")), Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void OneBrotherAloneStandsAloneAtTheFire()
        {
            AppDriver game = AtTheFire(1, "", "medic");
            RectF milo = Shown(game, "chars/hero_small_medic/left_0").Rect;
            Assert.That(milo.Left, Is.GreaterThan(Shown(game, "props/fire_barrel_0").Rect.Right - 1f), "nicht hinter der Tonne");
            Assert.That(game.App.Frame.Ui.Count(item => Key(item).StartsWith("chars/")), Is.EqualTo(1));
            TextTests.Check(game.App.Frame.Ui, "allein");
            Assert.That(Tail(game), Is.EqualTo(milo.Center.X).Within(1f));
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Frame.Ui.Any(item => Key(item) == "ui/bubble_tail"), Is.False, "Kai ist nur als Stimme dabei");
            Assert.That(game.App.Frame.Ui.Count(item => item.Content == TestContent.Db.Texts.All(HudStyle.NameKey(0))[0]), Is.EqualTo(1));
        }

        [Test]
        public void TheBubbleNamesTheSpeakerAndTypesHisLine()
        {
            AppDriver game = AtTheFire(1, "runner", "runner");
            string[] lines = TestContent.Db.Texts.All("dialogs.campfire_1").ToArray();
            string milo = TestContent.Db.Texts.All(HudStyle.NameKey(1))[0];
            Assert.That(lines[0], Does.StartWith(milo + ": "));
            Assert.That(Spoken(game).Length, Is.LessThan(lines[0].Length / 2), "wird getippt");
            Assert.That(Tail(game), Is.GreaterThan(FireX));
            game.Tap(GameKey.Enter);
            Assert.That(Spoken(game), Is.EqualTo(lines[0].Substring(milo.Length + 2)));
            game.Tap(GameKey.Enter);
            Assert.That(Tail(game), Is.LessThan(FireX), "jetzt spricht Kai");
            Assert.That(game.Sounds, Does.Contain("speech_blip"));
        }

        [Test]
        public void EveryCampfireLineNamesABrotherAndFits()
        {
            string[] names = { TestContent.Db.Texts.All(HudStyle.NameKey(0))[0], TestContent.Db.Texts.All(HudStyle.NameKey(1))[0] };
            for (int floor = 1; floor <= 9; floor++)
            {
                AppDriver game = AtTheFire(floor, "runner", "runner");
                string mild = "dialogs.campfire_" + floor + "_mild";
                bool isMild = game.Session.Run.SeasonOf(TestContent.Db.Floors.All[floor - 1]) != Season.Winter
                    && TestContent.Db.Texts.Contains(mild);
                IReadOnlyList<string> lines = TestContent.Db.Texts.All(isMild ? mild : "dialogs.campfire_" + floor);
                Assert.That(lines, Is.Not.Empty);
                Assert.That(lines.All(line => names.Any(name => line.StartsWith(name + ": ", StringComparison.Ordinal))), Is.True,
                    "Ebene " + floor);
                foreach (string line in lines)
                {
                    game.Tap(GameKey.Enter);
                    Assert.That(line, Does.EndWith(": " + Spoken(game)));
                    TextTests.Check(game.App.Frame.Ui, "Ebene " + floor);
                    game.Tap(GameKey.Enter);
                }
            }
        }

        [Test]
        public void MoreWindowsShineWithEveryFloor()
        {
            byte before = 0;
            for (int floor = 1; floor <= 9; floor++)
            {
                byte light = AtTheFire(floor, "runner", "runner").App.Frame.Ui.First(item => Key(item).Contains("_near_lit")).Color.A;
                Assert.That(light, Is.GreaterThan(before), "Ebene " + floor);
                before = light;
            }
        }

        [Test]
        public void TheBrothersStayInSightWhileChoosing()
        {
            AppDriver game = AtTheFire(1, "runner", "runner");
            game.Tap(GameKey.Escape);
            game.Wait(0.5f);
            List<UiItem> ui = game.App.Frame.Ui;
            TextTests.Check(ui, "Wahl");
            foreach (string figure in new[] { "chars/hero_big_runner/right_0", "chars/hero_small_runner/left_0" })
            {
                int index = ui.FindIndex(item => Key(item) == figure);
                RectF body = ui[index].Rect;
                var face = new RectF(body.X + 30f, body.Y + 26f, body.Width - 60f, body.Height - 26f);
                Assert.That(ui.Skip(index + 1).Any(item => item.Kind == UiKind.Panel && item.Rect.Width > 100f
                    && item.Rect.Overlaps(face)), Is.False, figure);
            }
        }

        private static string Key(in UiItem item)
        {
            return item.Kind == UiKind.Sprite ? item.Image.Key ?? "" : "";
        }

        private static UiItem Shown(AppDriver game, string key)
        {
            return game.App.Frame.Ui.Single(item => Key(item) == key);
        }

        private static float Tail(AppDriver game)
        {
            return Shown(game, "ui/bubble_tail").Rect.Center.X;
        }

        // Der Text der Blase: alles, was nach ihrem Zipfel in Lesegröße geschrieben ist.
        private static string Spoken(AppDriver game)
        {
            return string.Join(" ", game.App.Frame.Ui.SkipWhile(item => Key(item) != "ui/bubble_tail")
                .Where(item => item.Kind == UiKind.Text && item.FontSize == 21f && item.Content.Length > 0).Select(item => item.Content));
        }

        private static AppDriver AtTheFire(int floor, string big, string small)
        {
            var start = new StartOptions { Seed = 5, StartFloor = floor, BigClass = big, SmallClass = small, SkipsMenus = true };
            var game = new AppDriver(start: start);
            game.Session.Floor.Outcome = FloorOutcome.Completed;
            for (int i = 0; i < 60 && !(game.App.Screen is RestScreen); i++)
            {
                game.Frame();
            }

            game.Wait(0.2f);
            Assert.That(game.App.Screen, Is.InstanceOf<RestScreen>());
            return game;
        }
    }
}
