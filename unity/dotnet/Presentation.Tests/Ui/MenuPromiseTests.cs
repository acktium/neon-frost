using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft, dass Menüs sagen, was wirklich gilt: Zoom, Klassenkarte, Spielstand und was Gehen kostet (W-19).</summary>
    public sealed class MenuPromiseTests
    {
        [Test]
        public void ZoomKeyIsSavedAndNoOtherOptionResetsIt()
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves);
            game.StartRun();
            string before = game.App.Settings.Choice("zoom");
            game.Tap(GameKey.Plus);
            string zoomed = game.App.Settings.Choice("zoom");
            Assert.That(zoomed, Is.Not.EqualTo(before));
            game.App.Settings.Set("shake", TestContent.Db.Options["shake"].Choices[0].Id);
            game.Wait(2f);
            Assert.That(game.App.Settings.Choice("zoom"), Is.EqualTo(zoomed));
            Assert.That(game.App.Frame.View(0).Zoom, Is.EqualTo(game.App.Settings.Value("zoom")).Within(0.05f));
            Assert.That(new AppDriver(saves).App.Settings.Choice("zoom"), Is.EqualTo(zoomed));

            game.Tap(GameKey.Escape);
            game.Tap(GameKey.Plus);
            Assert.That(game.App.Settings.Choice("zoom"), Is.EqualTo(zoomed), "In der Pause zoomt niemand.");
        }

        [Test]
        public void OptionsReachTheRules()
        {
            var settings = new AppSettings(TestContent.Db);
            Assert.That(settings.ToRunOptions().TapsToInteract, Is.False);
            Assert.That(settings.ToRunOptions().HitStopFactor, Is.EqualTo(1f));
            settings.Set("interact_mode", "tap");
            settings.Set("hit_stop", "off");
            Assert.That(settings.ToRunOptions().TapsToInteract, Is.True);
            Assert.That(settings.ToRunOptions().HitStopFactor, Is.Zero);
        }

        [Test]
        public void ClassCardShowsWeaponValuesAndCooldown()
        {
            var game = new AppDriver();
            game.Tap(GameKey.Enter);
            ClassDef playable = TestContent.Db.Classes["runner"];
            WeaponDef gun = TestContent.Db.Weapons[playable.Guns[0]];
            string line = game.Texts.First(text => text.StartsWith(gun.Name + ":", System.StringComparison.Ordinal));
            Assert.That(line, Does.Contain("Schaden " + gun.Damage).And.Contain("Magazin " + gun.MagazineSize).And.Contain(" je s"));
            Assert.That(game.Shows(playable.AbilityName + ", alle " + playable.AbilityCooldownSeconds + " s"), Is.True);
        }

        [Test]
        public void TitleAndOverwriteDialogDescribeTheRun()
        {
            var saves = new MemorySaveStore();
            var first = new AppDriver(saves);
            first.StartRun();
            first.Session.Run.Statistics.PlaySeconds = 725f;
            first.Session.Floor.Outcome = FloorOutcome.Completed;
            first.Wait(0.3f);
            var game = new AppDriver(saves, new StartOptions { Seed = 5, Version = "0.4" });
            Assert.That(game.Shows("Version 0.4"), Is.True);
            Assert.That(game.Shows("12 min 5 s"), Is.True);
            Assert.That(game.Shows("Kai (" + TestContent.Db.Classes["runner"].Name + ")"), Is.True);
            TextTests.Check(game.App.Frame.Ui, "Titel mit Spielstand");
            game.Choose(1);
            Assert.That(game.Shows("Leben"), Is.True);
            Assert.That(game.Shows(TestContent.Db.Weapons["smg"].Name), Is.True);
            TextTests.Check(game.App.Frame.Ui, "Überschreiben");
            game.Tap(GameKey.Escape);
            game.Tap(GameKey.Up);
            game.Tap(GameKey.Enter);
            Assert.That(game.Shows("Start mit"), Is.True);
            TextTests.Check(game.App.Frame.Ui, "Fortsetzen");
        }

        [TestCase(1, 2, "menu.to_menu_chip")]
        [TestCase(3, 0, "menu.to_menu_setback")]
        [TestCase(1, 0, "menu.to_menu_ends")]
        [TestCase(1, -1, "menu.to_menu_text")]
        public void PauseSaysWhatLeavingCosts(int floor, int chips, string key)
        {
            var game = new AppDriver(start: new StartOptions { Seed = 5, StartFloor = floor });
            game.StartRun();
            if (chips >= 0)
            {
                game.Session.Run.Chips = chips;
                foreach (Player player in game.Session.Floor.Players)
                {
                    player.InvulnerableLeft = 0f;
                    DamageService.Apply(game.Session.Context, player, new HitRequest { Damage = 1e6f, Pos = player.Pos });
                }

                game.Wait(0.3f);
            }

            game.Tap(GameKey.Escape);
            game.Tap(GameKey.Up);
            game.Tap(GameKey.Enter);
            string start = TestContent.Db.Texts.All(key)[0].Substring(0, 40);
            Assert.That(string.Join(" ", game.Texts), Does.Contain(start));
            TextTests.Check(game.App.Frame.Ui, key);
            game.Tap(GameKey.Down);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Screen, Is.InstanceOf<TitleScreen>());
            bool isOver = key == "menu.to_menu_ends";
            Assert.That(game.Saves.TryLoad(SaveNames.Run, out _), Is.EqualTo(!isOver));
            Assert.That(new ProfileBook(game.Saves, true).Profile.Losses, Is.EqualTo(isOver ? 1 : 0));
        }

        [Test]
        public void FirstMessagesNameActionAndAbilityKey()
        {
            string tips = string.Join(" ", TestContent.Db.Texts.All("tips.start"));
            foreach (string action in new[] { "fire", "dodge", "interact", "ability" })
            {
                Assert.That(tips, Does.Contain("{key:" + action + "}"));
            }
        }
    }
}
