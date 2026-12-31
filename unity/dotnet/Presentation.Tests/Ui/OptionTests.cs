using System.Linq;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft Einstellungen und Tastenbelegung: im Menü geändert, sofort wirksam, gespeichert.</summary>
    public sealed class OptionTests
    {
        [Test]
        public void EveryOptionIsShownAndCanBeChangedAndIsSaved()
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves);
            game.Choose(1);
            Assert.That(game.App.Screen, Is.InstanceOf<OptionsScreen>());
            for (int i = 0; i < TestContent.Db.Options.Count; i++)
            {
                game.Tap(GameKey.Left);
                game.Tap(GameKey.Down);
            }

            var read = new AppDriver(saves);
            foreach (OptionDef option in TestContent.Db.Options.All)
            {
                bool isAtStart = option.DefaultChoice == option.Choices[0].Id && option.Choices.Count > 4;
                Assert.That(read.App.Settings.Choice(option.Id),
                    isAtStart ? Is.EqualTo(option.DefaultChoice) : Is.Not.EqualTo(option.DefaultChoice), option.Id);
            }
        }

        [TestCase("normal")]
        [TestCase("gentle")]
        [TestCase("strong")]
        public void HelpReachesTheRunningGame(string choice)
        {
            var game = new AppDriver();
            game.StartRun();
            game.App.Settings.Set("assist", choice);
            game.Wait(0.1f);
            AssistLevelDef expected = TestContent.Db.Tuning.Assist.Of(choice);
            Assert.That(game.Session.Run.Options.DamageTakenFactor, Is.EqualTo(expected.DamageTakenFactor));
            Assert.That(game.Session.Run.Options.ReviveSecondsFactor, Is.EqualTo(expected.ReviveSecondsFactor));
            Assert.That(game.Session.Run.Options.ReviveHealthFactor, Is.EqualTo(expected.ReviveHealthFactor));
            Assert.That(expected.DamageTakenFactor == 1f, Is.EqualTo(choice == "normal"));
        }

        [TestCase(0, 0)]
        [TestCase(2, 2)]
        [TestCase(9, 5)]
        public void WinsUnlockHolidayLevels(int wins, int highest)
        {
            var settings = new AppSettings(TestContent.Real);
            settings.NoteWins(wins);
            int offered = TestContent.Real.Options["holiday"].Choices.Count(choice => settings.IsOffered("holiday", choice.Id));
            Assert.That(offered, Is.EqualTo(highest + 1));
            settings.Set("holiday", "five");
            Assert.That(settings.HolidayLevel, Is.EqualTo(wins >= 5 ? 5 : 0), "Ohne die Siege zählt die Wahl nicht.");
        }

        [Test]
        public void HolidayLevelCountsFromTheNextNewRunOn()
        {
            var game = new AppDriver();
            game.StartRun();
            game.App.Settings.NoteWins(1);
            game.App.Settings.Set("holiday", "one");
            game.Wait(0.2f);
            Assert.That(game.Session.Run.HolidayLevel, Is.Zero);
        }

        [TestCase(GameKey.F11, GameKey.None)]
        [TestCase(GameKey.Enter, GameKey.LeftAlt)]
        public void FullscreenKeyTogglesOnceAndIsSaved(GameKey key, GameKey with)
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves);
            Screen title = game.App.Screen;
            Assert.That(game.App.Settings.IsWindow, Is.False);
            game.Raw.Keys.Set(with, true);
            game.Raw.Keys.Set(key, true);
            game.Wait(0.5f);

            // Alt zuerst los: Das noch gehaltene Enter darf kein Menü bestätigen.
            game.Raw.Keys.Set(with, false);
            game.Wait(0.2f);
            game.Raw.Keys.Set(key, false);
            game.Wait(0.2f);
            Assert.That(game.App.Settings.IsWindow, Is.True);
            Assert.That(game.App.Screen, Is.SameAs(title));
            Assert.That(new AppDriver(saves).App.Settings.IsWindow, Is.True);
            game.Tap(GameKey.F11);
            Assert.That(game.App.Settings.IsWindow, Is.False);
        }

        [Test]
        public void ResolutionsBeyondTheMonitorAreNotOffered()
        {
            AppSettings settings = new AppDriver().App.Settings;
            settings.Set("resolution", "2560x1440");
            Assert.That(settings.TryGetSize(out int width, out _) && width == 2560, Is.True);
            settings.FitMonitor(1920, 1080);
            Assert.That(settings.IsOffered("resolution", "2560x1440"), Is.False);
            Assert.That(settings.IsOffered("resolution", "1920x1080"), Is.True);
            Assert.That(settings.IsOffered("resolution", "native"), Is.True);
            Assert.That(settings.TryGetSize(out _, out _), Is.False, "Dann gilt die des Monitors.");
        }

        [Test]
        public void EveryFrameRateFitsTheStepsAndKeepsTheSpeed()
        {
            foreach (OptionChoiceDef choice in TestContent.Db.Options["frame_rate"].Choices)
            {
                var clock = new StepClock();
                int steps = 0;
                for (int frame = 0; frame < 60 / (int)choice.Value; frame++)
                {
                    steps += clock.Advance(choice.Value / 60f);
                }

                Assert.That(steps, Is.EqualTo(60).Within(1), choice.Name + " Bilder: eine Sekunde bleibt eine Sekunde.");
            }
        }

        [Test]
        public void LowerDetailDrawsLessButStaysReadable()
        {
            Assert.That(TestContent.Db.Options["detail"].Choices.Select(choice => choice.Value), Is.Ordered.Descending);
            Assert.That(TestContent.Db.Options["detail"].Choices.All(choice => choice.Value >= 0.5f && choice.Value <= 1f), Is.True);
        }

        [Test]
        public void TheMenuSkipsHiddenResolutions()
        {
            var game = new AppDriver();
            game.App.Settings.FitMonitor(1920, 1080);
            game.Choose(1);
            Assert.That(IsHelpShown(game, TestContent.Db.Options["resolution"]), Is.True, "Auflösung steht oben");
            game.Tap(GameKey.Left);
            Assert.That(game.App.Settings.Choice("resolution"), Is.EqualTo("1920x1080"));
        }

        [Test]
        public void VolumeStopsAtItsEndInsteadOfWrapping()
        {
            var game = new AppDriver();
            OptionDef master = TestContent.Db.Options["volume_master"];
            game.App.Settings.Set(master.Id, master.Choices[0].Id);
            game.Choose(1);
            while (!IsHelpShown(game, master))
            {
                game.Tap(GameKey.Down);
            }

            game.Tap(GameKey.Left);
            Assert.That(game.App.Settings.Choice(master.Id), Is.EqualTo(master.Choices[0].Id));
            game.Tap(GameKey.Right);
            Assert.That(game.App.Settings.Choice(master.Id), Is.EqualTo(master.Choices[1].Id));
        }

        [TestCase("side", SplitAxis.SideBySide)]
        [TestCase("stacked", SplitAxis.Stacked)]
        public void SplitAxisReachesTheSplitOptions(string choice, SplitAxis expected)
        {
            var settings = new AppSettings(TestContent.Db);
            settings.Set("split_axis", choice);
            var split = new SplitOptions();
            settings.Apply(split);
            Assert.That(split.Axis, Is.EqualTo(expected));
        }

        [Test]
        public void LargerDeadZoneChoiceIgnoresMoreOfTheStick()
        {
            var settings = new AppSettings(TestContent.Db);
            var options = new InputOptions();
            float last = -1f;
            foreach (OptionChoiceDef choice in TestContent.Db.Options["dead_zone"].Choices)
            {
                settings.Set("dead_zone", choice.Id);
                SettingsInput.Apply(TestContent.Db, settings, options);
                Assert.That(options.DeadZone, Is.GreaterThan(last));
                last = options.DeadZone;
            }
        }

        [Test]
        public void SilentMasterVolumeSilencesEverything()
        {
            var game = new AppDriver();
            game.StartRun();
            OptionDef master = TestContent.Db.Options["volume_master"];
            game.App.Settings.Set(master.Id, master.Choices.First(choice => choice.Value == 0f).Id);
            game.Wait(0.5f);
            Assert.That(game.App.Audio.Music.Gain, Is.EqualTo(0f));
            Assert.That(game.App.Audio.Loops, Is.Empty);
            Assert.That(game.App.Audio.Sounds, Is.Empty);
        }

        [Test]
        public void NewKeyWorksAtOnceSwapsWithTheOldOwnerAndIsSaved()
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves);
            OpenKeyboardBindings(game);
            InputSource dodge = game.App.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.Dodge);
            InputSource moveUp = game.App.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.MoveUp);
            game.Tap(GameKey.Enter);
            game.Tap(dodge.Key);
            Assert.That(game.App.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.MoveUp), Is.EqualTo(dodge));
            Assert.That(game.App.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.Dodge), Is.EqualTo(moveUp));
            var read = new AppDriver(saves);
            Assert.That(read.App.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.MoveUp), Is.EqualTo(dodge));
        }

        [Test]
        public void EscapeCancelsWaitingForAKeyWithoutLeavingTheScreen()
        {
            var game = new AppDriver();
            OpenKeyboardBindings(game);
            InputSource before = game.App.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.MoveUp);
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Escape);
            Assert.That(game.App.Screen, Is.InstanceOf<BindingsScreen>());
            Assert.That(game.App.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.MoveUp), Is.EqualTo(before));
        }

        [Test]
        public void HintsNameTheKeyThatIsBoundNow()
        {
            var settings = new AppSettings(TestContent.Db);
            var keys = new KeyNames(new UiTexts(TestContent.Db), settings);
            Assert.That(settings.Bindings.Rebind(DeviceKind.KeyboardMouse, GameAction.Interact, InputSource.Of(GameKey.K)),
                Is.EqualTo(RebindOutcome.Done));
            settings.NoteBindingsChange();
            Assert.That(keys.Fill("Drück {key:interact}!", DeviceKind.KeyboardMouse), Is.EqualTo("Drück K!"));
            Assert.That(keys.Fill("Drück {key:interact}!", DeviceKind.Gamepad), Is.Not.EqualTo("Drück K!"));
        }

        private static void OpenKeyboardBindings(AppDriver game)
        {
            game.Choose(2);
            Assert.That(game.App.Screen, Is.InstanceOf<ControlsScreen>());
            game.Tap(GameKey.Up);
            game.Tap(GameKey.Up);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Screen, Is.InstanceOf<BindingsScreen>());
        }

        private static bool IsHelpShown(AppDriver game, OptionDef option)
        {
            string all = string.Join(" ", game.Texts);
            return all.Contains(option.Help);
        }
    }
}
