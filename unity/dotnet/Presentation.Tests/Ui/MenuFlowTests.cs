using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Audio;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft den Weg durch die Menüs nur über Tasten: Titel, Heldenwahl, Partie, Pause, Rast, Ende.</summary>
    public sealed class MenuFlowTests
    {
        [Test]
        public void TitleOpensFirstWithoutASession()
        {
            var game = new AppDriver();
            Assert.That(game.App.Screen, Is.InstanceOf<TitleScreen>());
            Assert.That(game.Session, Is.Null);
            Assert.That(game.App.Audio.Music.Track, Is.Not.Empty);
            Assert.That(game.App.CapturesPointer, Is.False);
        }

        [Test]
        public void ScriptLeadsFromTitleIntoTheGameAndThroughPauseBack()
        {
            var game = new AppDriver();
            game.StartRun();
            Assert.That(game.App.Screen, Is.Null);
            Assert.That(game.App.Seats.Device(0), Is.EqualTo(SeatDevice.KeyboardMouse));
            Assert.That(game.App.Seats.PadId(1), Is.EqualTo(AppDriver.PadId));
            int tick = game.Session.Floor.Tick;
            Assert.That(tick, Is.GreaterThan(0));
            game.Tap(GameKey.Escape);
            Assert.That(game.App.Screen, Is.InstanceOf<PauseScreen>());
            tick = game.Session.Floor.Tick;
            game.Wait(1f);
            Assert.That(game.Session.Floor.Tick, Is.EqualTo(tick), "Pause hält an");
            Assert.That(game.App.Audio.Music.Gain, Is.GreaterThan(0f), "Musik läuft in der Pause weiter");
            game.Tap(PadButtons.Start);
            Assert.That(game.App.Screen, Is.Null, "auch das Gamepad darf weiterspielen");
            Assert.That(game.Session.Floor.Tick, Is.GreaterThan(tick));
        }

        [Test]
        public void ConfirmThatClosesThePauseMovesNobody()
        {
            var game = new AppDriver();
            game.StartRun();
            game.Tap(PadButtons.Start);
            game.Tap(PadButtons.A);
            Assert.That(game.App.Screen, Is.Null);
            Assert.That(game.Session.Floor.Players.All(player => player.Mode == PlayerMode.Free), Is.True);
        }

        [Test]
        public void EachDeviceChoosesItsOwnClassAndBrothersCanSwap()
        {
            var game = new AppDriver();
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            game.Tap(PadButtons.DpadRight);
            game.Tap(GameKey.Down);
            Assert.That(game.App.Seats.Device(1), Is.EqualTo(SeatDevice.KeyboardMouse), "jetzt spielt die Tastatur Milo");
            var select = (SelectScreen)game.App.Screen;
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            Assert.That(select.ClassOf(0), Is.Not.EqualTo(select.ClassOf(1)));
            game.Wait(TestContent.Real.Tuning.Menu.StartHoldSeconds + 0.2f);
            game.SkipIntro();
            Assert.That(game.Session.Floor.PlayerOf(BrotherId.Small).Class.Id, Is.EqualTo(select.ClassOf(1)));
        }

        [Test]
        public void PlayingAloneAsksFirst()
        {
            var game = new AppDriver(hasPad: false);
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Wait(TestContent.Real.Tuning.Menu.StartHoldSeconds + 0.5f);
            Assert.That(game.Session, Is.Null, "ein Bruder allein startet nicht von selbst");
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Down);
            game.Tap(GameKey.Enter);
            game.Wait(TestContent.Real.Tuning.Menu.StartHoldSeconds + 0.3f);
            game.SkipIntro();
            Assert.That(game.Session.Floor.Players.Count, Is.EqualTo(1));
        }

        [Test]
        public void BackUndoesReadyThenLeavesTheSeatThenTheScreen()
        {
            var game = new AppDriver();
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Escape);
            Assert.That(game.App.Seats.Device(0), Is.EqualTo(SeatDevice.KeyboardMouse));
            game.Tap(GameKey.Escape);
            Assert.That(game.App.Seats.Device(0), Is.EqualTo(SeatDevice.None));
            Assert.That(game.App.Screen, Is.InstanceOf<SelectScreen>());
            game.Tap(GameKey.Escape);
            Assert.That(game.App.Screen, Is.InstanceOf<TitleScreen>());
        }

        [Test]
        public void LostPadPausesOnceAndNamesTheBrother()
        {
            var game = new AppDriver();
            game.StartRun();
            game.SetPad(false);
            game.Wait(0.3f);
            Assert.That(game.App.Screen, Is.InstanceOf<PauseScreen>());
            Assert.That(game.Shows(TestContent.Db.Texts.All(Hud.HudStyle.NameKey(1))[0]), Is.True);
            game.Tap(GameKey.Escape);
            int tick = game.Session.Floor.Tick;
            game.Wait(0.5f);
            Assert.That(game.App.Screen, Is.Null, "derselbe Verlust pausiert nicht noch einmal");
            Assert.That(game.Session.Floor.Tick, Is.GreaterThan(tick));
        }

        [Test]
        public void LostFocusPausesOnce()
        {
            var game = new AppDriver();
            game.StartRun();
            game.Raw.Focused = false;
            game.Wait(0.3f);
            game.Raw.Focused = true;
            game.Wait(0.1f);
            Assert.That(game.App.Screen, Is.InstanceOf<PauseScreen>());
            game.Tap(GameKey.Escape);
            Assert.That(game.App.Screen, Is.Null);
        }

        [Test]
        public void SavedRunIsOfferedAndOverwritingAsksFirst()
        {
            var saves = new MemorySaveStore();
            var first = new AppDriver(saves);
            first.StartRun();
            string big = first.Session.Floor.PlayerOf(BrotherId.Big).Class.Id;
            var second = new AppDriver(saves);
            second.Choose(1);
            Assert.That(second.App.Screen, Is.InstanceOf<TitleScreen>(), "erst die Rückfrage");
            second.Tap(GameKey.Escape);
            second.Tap(GameKey.Up);
            second.StartRun();
            Assert.That(second.Session.Floor.PlayerOf(BrotherId.Big).Class.Id, Is.EqualTo(big));
        }

        [Test]
        public void BrokenSaveIsNamedAndNotOffered()
        {
            var saves = new MemorySaveStore();
            saves.TrySave(SaveNames.Run, "kaputt");
            var game = new AppDriver(saves);
            Assert.That(game.Shows(TestContent.Db.Texts.All("menu.broken_save")[0]), Is.True);
            game.StartRun();
            Assert.That(game.Session, Is.Not.Null);
        }

        [Test]
        public void ABrokenSaveIsReplacedByItsBackupAndTheMenuSaysSo()
        {
            var first = new BackupStore();
            var game = new AppDriver(first);
            game.StartRun();
            first.Backup = game.Session.CreateSave().Text;
            first.TrySave(SaveNames.Run, "kaputt");
            var second = new AppDriver(first);
            Assert.That(second.Shows(TestContent.Db.Texts.All("menu.backup_save")[0]), Is.True);
            Assert.That(second.Shows(TestContent.Db.Texts.All("menu.continue_run")[0]), Is.True);
            Assert.That(first.TryLoad(SaveNames.Run, out string text) && text == first.Backup, Is.True);
        }

        [Test]
        public void RestartAndMainMenuAskBeforeProgressIsLost()
        {
            var game = new AppDriver();
            game.StartRun();
            GameSession before = game.Session;
            game.Tap(GameKey.Escape);
            game.Choose(3);
            Assert.That(game.Session, Is.SameAs(before));
            game.Tap(GameKey.Down);
            game.Tap(GameKey.Enter);
            Assert.That(game.Session, Is.Not.SameAs(before));
            Assert.That(game.Session.Floor.Number, Is.EqualTo(before.Floor.Number));
            game.Tap(GameKey.Escape);
            game.Choose(4);
            game.Tap(GameKey.Down);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Screen, Is.InstanceOf<TitleScreen>());
            Assert.That(game.Session, Is.Null);
        }

        [Test]
        public void QuittingAfterASpentChipNeverBringsItBack()
        {
            var game = new AppDriver();
            game.StartRun();
            int chips = game.Session.Run.Chips;
            Assert.That(chips, Is.GreaterThan(0));
            foreach (Player player in game.Session.Floor.Players)
            {
                player.InvulnerableLeft = 0f;
                DamageService.Apply(game.Session.Context, player, new HitRequest { Damage = 100000f, Pos = player.Pos });
            }

            for (int i = 0; i < 600 && game.Session.Run.Chips == chips; i++)
            {
                game.Frame();
            }

            Assert.That(game.Session.Run.Chips, Is.EqualTo(chips - 1));
            Assert.That(game.Saves.TryLoad(SaveNames.Run, out string text), Is.True);
            Assert.That(SaveGame.TryRead(TestContent.Db, text, out SaveGame save, out _), Is.True);
            Assert.That(GameSession.Resume(TestContent.Db, save, new RunOptions()).Run.Chips, Is.EqualTo(chips - 1));
        }

        [Test]
        public void RestLeadsToTheNextFloorAndKeepsWaitingForBoth()
        {
            var game = new AppDriver();
            game.StartRun();
            game.Session.Floor.Outcome = FloorOutcome.Completed;
            game.Wait(0.3f);
            Assert.That(game.App.Screen, Is.InstanceOf<RestScreen>());
            Assert.That(game.Session.Phase, Is.EqualTo(SessionPhase.Rest));
            game.Tap(GameKey.Escape);
            game.Wait(0.5f);

            // Erst die gemeinsame Frage, dann ein Implantat wählen, dann bereit melden.
            game.AgreeAtTheFire();
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Wait(1f);
            Assert.That(game.App.Screen, Is.InstanceOf<RestScreen>(), "Milo ist noch nicht bereit");
            game.Tap(PadButtons.A);
            game.Tap(PadButtons.A);
            game.Wait(1f);
            Assert.That(game.App.Screen, Is.Null);
            Assert.That(game.Session.Floor.Number, Is.EqualTo(2));
        }

        [TestCase(SessionPhase.Victory)]
        [TestCase(SessionPhase.GameOver)]
        public void EndShowsStatisticsAndPlayAgainStartsAnew(SessionPhase phase)
        {
            int last = TestContent.Db.Tuning.Run.FloorCount;
            bool isVictory = phase == SessionPhase.Victory;
            var start = new StartOptions { Seed = 5, StartFloor = isVictory ? last : 1, StartStage = isVictory ? 5 : 1 };
            var game = new AppDriver(start: start);
            game.StartRun();
            game.Session.Run.Chips = 0;
            game.Session.Floor.Outcome = isVictory ? FloorOutcome.Completed : FloorOutcome.Defeat;
            game.Wait(0.7f);
            if (isVictory)
            {
                game.VoteOnTheSummit();
            }

            Assert.That(game.Session.Phase, Is.EqualTo(phase));
            Assert.That(game.App.Screen, Is.InstanceOf<EndScreen>());
            Assert.That(game.Saves.TryLoad(SaveNames.Run, out _), Is.False, "ein beendeter Lauf lässt sich nicht fortsetzen");
            if (isVictory)
            {
                game.Tap(GameKey.Escape);
            }

            Assert.That(game.Shows(TestContent.Db.Texts.All("menu.stat_kills")[0]), Is.True);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Screen, Is.Null);
            Assert.That(game.Session.Floor.Number, Is.EqualTo(1));
        }

        [Test]
        public void QuitIsRequestedFromTheTitle()
        {
            var game = new AppDriver();
            game.Tap(GameKey.Up);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.QuitRequested, Is.True);
        }

        [Test]
        public void HiddenClassesAreNotOfferedUntilUnlocked()
        {
            var game = new AppDriver();
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            foreach (ClassDef hidden in TestContent.Db.Classes.All.Where(playable => playable.IsHidden))
            {
                for (int i = 0; i < TestContent.Db.Classes.Count; i++)
                {
                    Assert.That(game.Shows(hidden.Name), Is.False);
                    game.Tap(GameKey.Right);
                }
            }
        }

        /// <summary>Speicher mit genau einer Sicherung des Laufs.</summary>
        private sealed class BackupStore : ISaveStore
        {
            private readonly MemorySaveStore _files = new MemorySaveStore();

            public string Backup { get; set; }

            public bool TryLoad(string name, out string text) => _files.TryLoad(name, out text);

            public bool TrySave(string name, string text) => _files.TrySave(name, text);

            public bool TryRecover(string name, out string text)
            {
                text = name == SaveNames.Run ? Backup : null;
                return text != null && _files.TrySave(name, text);
            }

            public void Delete(string name) => _files.Delete(name);
        }
    }
}
