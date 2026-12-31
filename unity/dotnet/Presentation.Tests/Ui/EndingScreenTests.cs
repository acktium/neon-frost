using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft Abstimmung auf der Spitze und Endbild: Bedienung, Texte, Musik und der Eintrag im Profil.</summary>
    public sealed class EndingScreenTests
    {
        private static readonly EndingTuning Endings = TestContent.Real.Tuning.Endings;

        [Test]
        public void EveryEndingShowsItsOwnTitleAndFits()
        {
            foreach (EndingDef ending in Endings.All)
            {
                AppDriver game = AtSummit();
                Prepare(game.Session.Run, ending);
                game.VoteOnTheSummit();
                Assert.That(game.App.Screen, Is.InstanceOf<EndScreen>());
                Assert.That(game.Session.Run.Ending, Is.EqualTo(ending.Id));
                Assert.That(game.App.Audio.Music.Track, Is.Not.Empty, ending.Id);
                TextTests.Check(game.App.Frame.Ui, ending.Id + ", Ausklang");
                game.Tap(GameKey.Escape);
                Assert.That(game.Shows(TestContent.Real.Texts.All("endings." + ending.Id + "_title")[0]), Is.True);
                Assert.That(game.Shows("Neues Ende"), Is.True);
                TextTests.Check(game.App.Frame.Ui, ending.Id);
            }
        }

        [Test]
        public void AQuarrelOnTheSummitWaitsAndThenTakesTheLeftCard()
        {
            AppDriver game = AtSummit();
            Assert.That(game.App.Screen, Is.InstanceOf<SummitScreen>());
            TextTests.Check(game.App.Frame.Ui, "Gespräch auf der Spitze");
            game.Tap(GameKey.Escape);
            game.Wait(0.5f);
            Assert.That(game.Shows(TestContent.Real.Texts.All("campfire.core_first")[0]), Is.True);
            Assert.That(game.Shows("Nächste Ebene"), Is.False, "Es kommt keine mehr.");
            TextTests.Check(game.App.Frame.Ui, "Abstimmung");
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Right);
            game.Tap(PadButtons.DpadRight);
            game.Tap(PadButtons.A);
            game.Wait(TestContent.Real.Tuning.Campfire.QuarrelSeconds - 1f);
            Assert.That(game.Session.Phase, Is.EqualTo(SessionPhase.Summit));
            game.Wait(1.5f);
            Assert.That(game.Session.Phase, Is.EqualTo(SessionPhase.Victory));
            Assert.That(game.Session.Run.City.Decisions.Last().Answer, Is.Zero);
        }

        [Test]
        public void AClosedGameContinuesOnTheSummit()
        {
            AppDriver before = AtSummit();
            Assert.That(before.Saves.TryLoad(SaveNames.Run, out string text), Is.True);
            Assert.That(SaveGame.TryRead(TestContent.Real, text, out SaveGame save, out _), Is.True);
            Assert.That(GameSession.Resume(TestContent.Real, save).Phase, Is.EqualTo(SessionPhase.Summit));
        }

        [TestCase(1, false)]
        [TestCase(3, true)]
        public void GameOverSpeaksOfTheSeason(int floor, bool isMild)
        {
            var game = new AppDriver(start: new StartOptions { Seed = 5, StartFloor = floor }, content: TestContent.Real);
            game.StartRun();
            game.Session.Floor.Outcome = FloorOutcome.Defeat;
            game.Wait(3f);
            Assert.That(game.App.Screen, Is.InstanceOf<EndScreen>());
            Assert.That(game.Shows(TestContent.Real.Texts.All("menu.over_title" + (isMild ? "_mild" : ""))[0]), Is.True);
            TextTests.Check(game.App.Frame.Ui, "Endbild");
        }

        private static AppDriver AtSummit()
        {
            int last = TestContent.Real.Tuning.Run.FloorCount;
            var start = new StartOptions { Seed = 5, StartFloor = last, StartStage = TestContent.Real.Floors.All[last - 1].LastStage };
            var game = new AppDriver(start: start, content: TestContent.Real);
            game.StartRun();
            game.Session.Floor.Outcome = FloorOutcome.Completed;
            game.Wait(0.7f);
            return game;
        }

        // Stellt das Gedächtnis so, dass nach der linken Karte genau dieses Ende folgt.
        private static void Prepare(RunState run, EndingDef ending)
        {
            run.City.BrotherTrust = 80;
            run.City.Trust = !ending.IsForAnyPath && ending.Path == CityPath.Rescue ? 20 : -4;
            run.City.Fear = ending.Path == CityPath.Doom ? 20 : 0;
            run.City.Gang = ending.Path == CityPath.Takeover ? 20 : 0;
            run.Statistics.SecretRooms = ending.MinSecretRooms;
            run.City.Quarrels = ending.MinQuarrels;
        }
    }
}
