using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft das Profil über mehrere Läufe: Es zählt alles genau einmal, merkt Bestwerte und schaltet frei.</summary>
    public sealed class ProfileTests
    {
        [Test]
        public void TotalsAddUpOverTwoRunsAndSurviveTheProgram()
        {
            var saves = new MemorySaveStore();
            PlayAndLose(saves, kills: 4);
            PlayAndLose(saves, kills: 7);
            PlayerProfile profile = ProfileOf(saves);
            Assert.That(profile.RunsStarted, Is.EqualTo(2));
            Assert.That(profile.Losses, Is.EqualTo(2));
            Assert.That(profile.Total(StatisticKind.Kills), Is.EqualTo(11d));
            Assert.That(profile.MostKills, Is.EqualTo(7));
            Assert.That(profile.WeaponKills["katana"], Is.EqualTo(11));
            Assert.That(profile.Total(StatisticKind.PlaySeconds), Is.GreaterThan(0d));
        }

        [Test]
        public void LeavingContinuingAndRestartingCountNothingTwice()
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves);
            game.StartRun();
            game.Session.Run.Statistics.Kills = 5;
            RestartFloor(game);
            Assert.That(ProfileOf(saves).Total(StatisticKind.Kills), Is.EqualTo(5d));
            game.Session.Run.Statistics.Kills = 3;
            LeaveToTitle(game);
            Assert.That(ProfileOf(saves).Total(StatisticKind.Kills), Is.EqualTo(5d), "Die Ebene von vorn zählt nicht noch einmal.");

            var again = new AppDriver(saves);
            again.StartRun();
            LeaveToTitle(again);
            PlayerProfile profile = ProfileOf(saves);
            Assert.That(profile.Total(StatisticKind.Kills), Is.EqualTo(5d));
            Assert.That(profile.RunsStarted, Is.EqualTo(1), "Fortsetzen ist kein neuer Lauf.");
            Assert.That(profile.Wins + profile.Losses, Is.Zero);
        }

        [Test]
        public void FirstRunSetsNoRecordAndABetterSecondOneDoes()
        {
            var saves = new MemorySaveStore();
            string mark = TestContent.Db.Texts.All("menu.new_record")[0];
            Assert.That(PlayAndLose(saves, kills: 4).Shows(mark), Is.False);
            Assert.That(PlayAndLose(saves, kills: 3).Shows(mark), Is.False);
            AppDriver best = PlayAndLose(saves, kills: 9);
            Assert.That(best.Shows(mark), Is.True);
            Assert.That(best.Shows(TestContent.Db.Weapons["katana"].Name + " (9)"), Is.True, "Lieblingswaffe");
            TextTests.Check(best.App.Frame.Ui, "Ende");
        }

        [Test]
        public void WinCountsForClassesPairAndBestTime()
        {
            var saves = new MemorySaveStore();
            var start = new StartOptions { Seed = 5, StartFloor = TestContent.Db.Tuning.Run.FloorCount, StartStage = 5 };
            var game = new AppDriver(saves, start);
            game.StartRun();
            game.Session.Floor.Outcome = FloorOutcome.Completed;
            game.Wait(1f);
            game.VoteOnTheSummit();
            Assert.That(game.App.Screen, Is.InstanceOf<EndScreen>());
            TextTests.Check(game.App.Frame.Ui, "Abspann");
            PlayerProfile profile = ProfileOf(saves);
            Assert.That(profile.Wins, Is.EqualTo(1));
            Assert.That(profile.WinsByClass.Count, Is.EqualTo(2));
            Assert.That(profile.WinsByPair.Single().Key, Is.EqualTo("ghost+runner"));
            Assert.That(profile.BestWinSeconds, Is.GreaterThan(0f));
            Assert.That(profile.Endings.Single(), Is.EqualTo(new System.Collections.Generic.KeyValuePair<string, int>(
                game.Session.Run.Ending, 1)));
            Assert.That(profile.DeepestFloor, Is.EqualTo(TestContent.Db.Tuning.Run.FloorCount));
        }

        [Test]
        public void CityBrightensAndTheSunRises()
        {
            MenuTuning menu = TestContent.Real.Tuning.Menu;
            Assert.That(CityDawn.LightAt(menu, 0f), Is.EqualTo(0.22f).Within(0.001f));
            Assert.That(CityDawn.LightAt(menu, 8f), Is.GreaterThan(CityDawn.LightAt(menu, 2f)));
            Assert.That(CityDawn.LightAt(menu, 16f), Is.EqualTo(1f));
            Assert.That(CityDawn.SunAt(menu, 0f), Is.Zero);
            Assert.That(CityDawn.SunAt(menu, 16f), Is.LessThan(1f));
            Assert.That(CityDawn.SunAt(menu, 24f), Is.EqualTo(1f));
        }

        [Test]
        public void TrialRunsCountNothing()
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves, new StartOptions { Seed = 5, CountsInProfile = false });
            game.StartRun();
            game.Session.Run.Statistics.Kills = 5;
            LeaveToTitle(game);
            Assert.That(saves.TryLoad(SaveNames.Profile, out _), Is.False);
        }

        [Test]
        public void ClosingTheWindowBooksTheRest()
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves);
            game.App.BookProfile();
            game.StartRun();
            game.Session.Run.Statistics.Kills = 5;
            game.App.BookProfile();
            Assert.That(ProfileOf(saves).Total(StatisticKind.Kills), Is.EqualTo(5d));
        }

        [Test]
        public void StatisticsPageOpensFromTheTitleAndFits()
        {
            var saves = new MemorySaveStore();
            var empty = new AppDriver(saves);
            empty.Choose(3);
            Assert.That(empty.App.Screen, Is.InstanceOf<StatisticsScreen>());
            TextTests.Check(empty.App.Frame.Ui, "leere Statistik");
            empty.Tap(GameKey.Escape);
            Assert.That(empty.App.Screen, Is.InstanceOf<TitleScreen>());

            string full = "laeufe=120\nsiege=60\nbestzeit=5000\ntiefste_ebene=10\nsumme.PlaySeconds=999999\nsumme.DamageDealt=9999999\n"
                + string.Concat(TestContent.Real.Tuning.Endings.All.Select(ending => "ende." + ending.Id + "=3\n")) + "ende.unbekannt=1\n"
                + "summe.Distance=48000\nwaffe.launcher=99999\nkaputt\nsieg_duo.medic+pyro=9\n"
                + string.Concat(TestContent.Db.Classes.All.Select(playable => "sieg_klasse." + playable.Id + "=88\n"));
            saves.TrySave(SaveNames.Profile, full);
            var game = new AppDriver(saves);
            game.Choose(3);
            TextTests.Check(game.App.Frame.Ui, "volle Statistik");
            Assert.That(game.Shows("1 km"), Is.True);
            Assert.That(game.Shows("6 von 6 gesehen"), Is.True);
            Assert.That(game.Shows("277 h 46 min"), Is.True);
        }

        [Test]
        public void SecretKeysUnlockTheHiddenClassForGood()
        {
            var saves = new MemorySaveStore();
            ClassDef hidden = TestContent.Db.Classes.All.Single(playable => playable.IsHidden);
            var game = new AppDriver(saves);
            foreach (GameKey key in new[]
            {
                GameKey.Up, GameKey.Up, GameKey.Down, GameKey.Down, GameKey.Left, GameKey.Right, GameKey.Left, GameKey.Right
            })
            {
                Assert.That(game.Shows(hidden.Name), Is.False);
                game.Tap(key);
            }

            Assert.That(game.Shows(hidden.Name), Is.True);
            Assert.That(game.Sounds, Does.Contain("jingle"));

            var later = new AppDriver(saves);
            later.Tap(GameKey.Enter);
            later.Tap(GameKey.Enter);
            bool isOffered = false;
            for (int i = 0; i < TestContent.Db.Classes.Count && !isOffered; i++)
            {
                later.Tap(GameKey.Right);
                isOffered = later.Shows(hidden.Name);
            }

            Assert.That(isOffered, Is.True);
            TextTests.Check(later.App.Frame.Ui, "Geheimklasse");
            later.Tap(PadButtons.A);
            later.Tap(GameKey.Enter);
            later.Tap(PadButtons.A);
            later.Wait(TestContent.Real.Tuning.Menu.StartHoldSeconds + 0.2f);
            later.SkipIntro();
            Assert.That(later.Session.Floor.PlayerOf(BrotherId.Big).Class.Id, Is.EqualTo(hidden.Id));
        }

        private static PlayerProfile ProfileOf(ISaveStore saves)
        {
            return new ProfileBook(saves, true).Profile;
        }

        private static AppDriver PlayAndLose(ISaveStore saves, int kills)
        {
            var game = new AppDriver(saves);
            game.StartRun();
            RunStatistics statistics = game.Session.Run.Statistics;
            statistics.Kills = kills;
            for (int i = 0; i < kills; i++)
            {
                StatisticCount.AddTo(statistics.WeaponKillList, "katana");
            }

            game.Session.Floor.Outcome = FloorOutcome.Defeat;
            game.Wait(0.7f);
            Assert.That(game.App.Screen, Is.InstanceOf<EndScreen>());
            return game;
        }

        private static void RestartFloor(AppDriver game)
        {
            game.Tap(GameKey.Escape);
            game.Choose(3);
            game.Tap(GameKey.Down);
            game.Tap(GameKey.Enter);
        }

        private static void LeaveToTitle(AppDriver game)
        {
            game.Tap(GameKey.Escape);
            game.Choose(4);
            game.Tap(GameKey.Down);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Screen, Is.InstanceOf<TitleScreen>());
        }
    }
}
